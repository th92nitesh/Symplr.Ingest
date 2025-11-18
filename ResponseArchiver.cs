using System.Text.Json;
using System.Text;

namespace Symplr.PushContracts.Util
{
    public static class ResponseArchiver
    {
        public static async Task<string> SaveJsonAsync(string dir, string filePrefix, string body, CancellationToken ct)
        {
            Directory.CreateDirectory(dir);
            var safePrefix = Sanitize(filePrefix);
            var path = Path.Combine(dir, $"{safePrefix}_{Guid.NewGuid():N}.json");

            string content = body;
            try
            {
                using var doc = JsonDocument.Parse(body);
                content = JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true });
            }
            catch { /* not JSON -> write raw */ }

            await File.WriteAllTextAsync(path, content, Encoding.UTF8, ct);
            return path;
        }

        public static string Sanitize(string s)
        {
            foreach (var ch in Path.GetInvalidFileNameChars())
                s = s.Replace(ch, '_');
            return s.Replace(' ', '_').Trim();
        }
    }
}