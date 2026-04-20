using System.Text.Json;
using AiAPI.Dtos;
using AiAPI.Options;
using Microsoft.Extensions.Options;

namespace AiAPI.Services;

public sealed class AiTagService
{
    private readonly OpenRouterClient _client;
    private readonly OpenRouterOptions _opt;
    private readonly LearningCacheService _cache;
    private readonly CoreTagClient _coreTagClient;

    public AiTagService(
        OpenRouterClient client,
        IOptions<OpenRouterOptions> opt,
        LearningCacheService cache,
        CoreTagClient coreTagClient)
    {
        _client = client;
        _opt = opt.Value;
        _cache = cache;
        _coreTagClient = coreTagClient;
    }

    public async Task<List<SuggestedTag>> SuggestAsync(string content, CancellationToken ct)
    {
        // 1) Lấy tags có sẵn từ DB (Core API)
        var dbTags = await _coreTagClient.GetTagNamesAsync(ct);

        // tránh prompt quá dài -> giới hạn (tùy bạn chỉnh 100/200/300)
        var allowedTags = dbTags
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(200)
            .ToList();

        // Nếu DB chưa có tag nào thì fallback: trả rỗng (hoặc bạn muốn AI tự bịa thì bỏ đoạn này)
        if (allowedTags.Count == 0)
            return new List<SuggestedTag>();

        // 2) Learning cache (boost)
        var boost = _cache.GetTopTags(10);
        var boostLine = boost.Count == 0 ? "" : $"User frequently selected tags: {string.Join(", ", boost)}";

        // 3) Prompt: CHỈ CHỌN TRONG allowedTags
        var system = """
You select existing tags for a news article.
You MUST ONLY choose tags from the provided allowedTags list.
Return ONLY valid JSON in EXACT schema:
[
  {"tag":"string","confidence":0.0}
]

Rules:
- 5 to 10 tags
- tag must match EXACTLY one value from allowedTags (case-insensitive)
- confidence 0..1
- JSON only, no markdown, no explanation
""";

        var user = $"""
allowedTags:
{string.Join(", ", allowedTags)}

content:
{content}

{boostLine}
""";

        // 4) Call OpenRouter
        var raw = await _client.ChatAsync(_opt.Model, system, user, ct);

        // 5) Parse JSON
        var result = ParseJsonArray(raw);

        // 6) Lọc lại lần cuối để đảm bảo chỉ tag trong DB
        var allowedSet = new HashSet<string>(allowedTags, StringComparer.OrdinalIgnoreCase);

        result = result
            .Where(x => x != null && !string.IsNullOrWhiteSpace(x.Tag))
            .Select(x =>
            {
                x.Tag = x.Tag.Trim();
                return x;
            })
            .Where(x => allowedSet.Contains(x.Tag))
            .ToList();

        return result;
    }

    private static List<SuggestedTag> ParseJsonArray(string raw)
    {
        var start = raw.IndexOf('[');
        var end = raw.LastIndexOf(']');

        if (start < 0 || end <= start) return new List<SuggestedTag>();

        var json = raw.Substring(start, end - start + 1);

        try
        {
            return JsonSerializer.Deserialize<List<SuggestedTag>>(
                       json,
                       new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                   ) ?? new List<SuggestedTag>();
        }
        catch
        {
            return new List<SuggestedTag>();
        }
    }
}