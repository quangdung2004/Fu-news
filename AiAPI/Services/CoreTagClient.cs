using System.Text.Json;

namespace AiAPI.Services
{
    public class CoreTagClient
    {
        private readonly HttpClient _http;

        public CoreTagClient(IHttpClientFactory factory)
        {
            _http = factory.CreateClient("CoreApi");
        }

        public async Task<List<string>> GetTagNamesAsync(CancellationToken ct)
        {
            var res = await _http.GetAsync("api/tag", ct);
            res.EnsureSuccessStatusCode();

            var json = await res.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);

            // Core API: ApiResponse<List<TagResponseDto>>
            // => { success, message, data: [ { tagId, tagName, ... } ] }
            if (!doc.RootElement.TryGetProperty("data", out var dataEl) || dataEl.ValueKind != JsonValueKind.Array)
                return new List<string>();

            var list = new List<string>();

            foreach (var item in dataEl.EnumerateArray())
            {
                // JSON thường serialize camelCase => tagName/tagId
                // nhưng để chắc: check cả TagName/tagName
                if (item.TryGetProperty("tagName", out var tagName1))
                    list.Add(tagName1.GetString() ?? "");
                else if (item.TryGetProperty("TagName", out var tagName2))
                    list.Add(tagName2.GetString() ?? "");
            }

            return list
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}