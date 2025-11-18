#nullable enable
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Polly;

//using Symplr.Ingest.Symplr.Ingest.Models;
using Symplr.PushContracts.Models;
using Symplr.PushContracts.Util;

namespace Symplr.PushContracts.Api
{
    public sealed class SymplrApiClient
    {
        private readonly HttpClient _http;
        private readonly SymplrSettings _s;

        private string? _ticket;
        private DateTimeOffset _ticketExpiresUtc = DateTimeOffset.MinValue;
        private readonly object _ticketLock = new();

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public SymplrApiClient(HttpClient http, SymplrSettings settings)
        {
            _http = http;
            _s = settings;
            _http.Timeout = TimeSpan.FromSeconds(_s.RequestTimeoutSeconds);
        }

        public async Task<(bool ok, string body, int status)> PostFacilityContractAsync(FacilityContract contract, CancellationToken ct = default)
        {
            // var ticket = await GetValidTicketAsync(ct);
            // string  ticket = "dPX1bGuCbjS5c515PHCg9djfxNwLn+UWSmH0Pt3Bntu74qUKoT8aytWCE/cgYQJxzhnchU10NSOTwa0NUNEHqhXaS/i68Jid89mM0hC/p9g=";
            string ticket = _s.AccessKey;
            var url = $"{_s.BaseUrl.TrimEnd('/')}{_s.PostContractsPath}";

            string id = "Postapi_contracts_provider" + contract.ContractId;

            var payload = JsonSerializer.Serialize(contract, JsonOpts);

            var saved = await ResponseArchiver.SaveJsonAsync(_s.JsonFolder, id, payload, ct);
            //logger.Info($"contractID={id} OK — saved {saved}");

            using var req = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };

            // per your curl
            req.Headers.TryAddWithoutValidation("ticket", ticket);
            req.Headers.TryAddWithoutValidation("datasource", _s.Datasource);

            using var resp = await _http.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            var status = (int)resp.StatusCode;

            if (resp.IsSuccessStatusCode)
                return (true, string.IsNullOrWhiteSpace(body) ? "201/200 OK" : body, status);

            return (false, body, status);
        }


        // ---- token cache (24h with early refresh) ----
        private async Task<string> GetValidTicketAsync(CancellationToken ct)
        {
            lock (_ticketLock)
            {
                if (!string.IsNullOrWhiteSpace(_ticket) &&
                    DateTimeOffset.UtcNow.AddSeconds(_s.AuthExpirySkewSeconds) < _ticketExpiresUtc)
                {
                    return _ticket!;
                }
            }

            var url = $"{_s.BaseUrl.TrimEnd('/')}{_s.AuthPath}";
            using var req = new HttpRequestMessage(HttpMethod.Post, url);

            // values come from appsettings.json via SymplrSettings
            req.Headers.TryAddWithoutValidation("clientID", _s.ClientId);
            req.Headers.TryAddWithoutValidation("clientKey", _s.ClientSecret);
            req.Headers.TryAddWithoutValidation("userid", _s.UserId);
            req.Headers.TryAddWithoutValidation("datasource", _s.Datasource);

            using var resp = await _http.SendAsync(req, ct);
            var raw = await resp.Content.ReadAsStringAsync(ct);
            resp.EnsureSuccessStatusCode();

            ParseTicket(raw, out var ticket, out var expiresUtc);

            lock (_ticketLock)
            {
                _ticket = ticket;
                _ticketExpiresUtc = expiresUtc;
            }
            return ticket;
        }


        private static void ParseTicket(string raw, out string ticket, out DateTimeOffset expiresUtc)
        {
            try
            {
                //if (raw.TrimStart().StartsWith("[") || raw.TrimStart().StartsWith("\""))
                //{
                //    var arr = JsonSerializer.Deserialize<string[]>(raw);
                //    if (arr is { Length: > 0 }) raw = arr[0];
                //}
            }
            catch { /* ignore */ }

            var parts = raw.Split(':', StringSplitOptions.TrimEntries);
            ticket = parts.Length > 0 ? parts[0] : throw new InvalidOperationException("No ticket in response.");

            if (parts.Length >= 3 && DateTimeOffset.TryParse(parts[2], out var explicitUtc))
                expiresUtc = explicitUtc;
            else if (parts.Length >= 2 && int.TryParse(parts[1], out var seconds))
                expiresUtc = DateTimeOffset.UtcNow.AddSeconds(seconds);
            else
                expiresUtc = DateTimeOffset.UtcNow.AddHours(24).AddMinutes(-5);
        }
    }
}
