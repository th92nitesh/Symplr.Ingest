using Microsoft.Extensions.Configuration;
using Polly;
using Polly.Retry;
using Symplr.PushContracts.Api;
using Symplr.PushContracts.Data;
using Symplr.PushContracts.Models;
using Symplr.PushContracts.Util;
using System.Net.Http;

// ---------------- config ----------------
var cfg = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: false)
    .AddEnvironmentVariables()
    .Build();

var symplr = cfg.GetSection("Symplr").Get<SymplrSettings>()!;
var sql = cfg.GetSection("Sql").Get<SqlSettings>()!;
var run = cfg.GetSection("Run").Get<RunSettings>()!;
var retry = cfg.GetSection("Run:Retry").Get<RetrySettings>() ?? new RetrySettings();

var successDir = cfg.GetSection("Run")["SuccessOutputDir"] ?? "out/success";
var failureDir = cfg.GetSection("Run")["FailureOutputDir"] ?? "out/failure";

var logger = new SimpleFileLogger(run.LogFile);

// Ctrl+C to cancel
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

// deps
using var http = new HttpClient();
var api = new SymplrApiClient(http, symplr);
var repo = new FacilityContractRepository(sql.ConnectionString);

// ------------- load data -------------
logger.Info("Loading source data from SQL...");
List<FacilityContract> rows;
try
{
    rows = await repo.ReadAllFacilityContractAsync();
    logger.Info($"Loaded {rows.Count} record(s).");
}
catch (Exception ex)
{
    logger.Error($"Failed reading source table: {ex.Message}");
    return;
}

if (rows.Count == 0)
{
    logger.Warn("No rows to process. Exiting.");
    return;
}

// Optional quick test:
// rows = rows.Take(2).ToList();

// ------------- retry policy (no retry on 4xx) -------------
var postPolicy = BuildPostPolicy(logger);

// ------------- parallel processing -------------
var options = new ParallelOptions
{
    MaxDegreeOfParallelism = Math.Max(1, run.MaxConcurrency),
    CancellationToken = cts.Token
};

int total = rows.Count;
int processed = 0, okCount = 0, failCount = 0;

logger.Info($"Starting parallel push with MaxConcurrency={options.MaxDegreeOfParallelism} …");

await Parallel.ForEachAsync(rows, options, async (contract, ct) =>
{
    var id = contract.ContractId ?? "(null)";
    var ctx = new Context { ["contractID"] = id };

    var outcome = await postPolicy.ExecuteAndCaptureAsync(
        (context, token) => api.PostFacilityContractAsync(contract, token), // returns (ok, body, status)
        ctx,
        ct);

    if (outcome.Outcome == OutcomeType.Successful && outcome.Result.ok)
    {
        // Save success JSON
        var saved = await ResponseArchiver.SaveJsonAsync(successDir, id, outcome.Result.body, ct);
        logger.Info($"contractID={id} OK — saved {saved}");
        Interlocked.Increment(ref okCount);
    }
    else
    {
        // Final failure (includes 4xx with no retries)
        var status = outcome.Outcome == OutcomeType.Successful ? outcome.Result.status : 0;
        var rawMsg = outcome.FinalException?.Message ?? outcome.Result.body ?? "no body";
        var shortReason = ResponseArchiver.Sanitize(SummarizeForName(rawMsg));
        var prefix = $"{id}_{status}_{shortReason}";

        var saved = await ResponseArchiver.SaveJsonAsync(failureDir, prefix, rawMsg, ct);
        logger.Error($"contractID={id} FAILED (HTTP {status}) — saved {saved}");
        Interlocked.Increment(ref failCount);
    }

    var p = Interlocked.Increment(ref processed);
    if (p % 200 == 0)
        logger.Info($"Progress: {p}/{total} processed | OK={okCount} FAIL={failCount}");
});

logger.Info($"Done. Total={total}, OK={okCount}, Failed={failCount}");

// ================= helpers =================

static AsyncRetryPolicy<(bool ok, string body, int status)> BuildPostPolicy(SimpleFileLogger logger)
{
    // simple: 3 total tries; retry only on 5xx/timeouts/network
    const int totalTries = 3;
    TimeSpan Delay() => TimeSpan.FromSeconds(2);

    return Policy<(bool ok, string body, int status)>
        .Handle<HttpRequestException>()                 // network issues
        .Or<TaskCanceledException>(_ => true)           // timeouts (not user cancel)
        .OrResult(r => !r.ok && r.status >= 500)        // server errors only
        .WaitAndRetryAsync(
            retryCount: totalTries - 1,
            sleepDurationProvider: _ => Delay(),
            onRetryAsync: (outcome, delay, attempt, context) =>
            {
                var id = context.TryGetValue("contractID", out var v) ? v?.ToString() ?? "(null)" : "(unknown)";
                var reason = Summ(outcome.Exception?.Message ?? outcome.Result.body);
                logger.Warn($"contractID={id} retry {attempt + 1}/{totalTries} in {delay.TotalMilliseconds:N0} ms — {reason}");
                return Task.CompletedTask;
            });
}

static string Summ(string? s) =>
    string.IsNullOrWhiteSpace(s) ? "no message" : (s.Length <= 160 ? s : s[..160] + "…");

static string SummarizeForName(string s)
{
    var t = s.Replace("\r", " ").Replace("\n", " ");
    if (t.Contains("duplicate", StringComparison.OrdinalIgnoreCase)) return "duplicate";
    if (t.Contains("unique key", StringComparison.OrdinalIgnoreCase)) return "unique_key";
    if (t.Length <= 40) return t;
    return t[..40];
}