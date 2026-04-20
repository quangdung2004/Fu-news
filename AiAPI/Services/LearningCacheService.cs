using System.Text.Json;

namespace AiAPI.Services;

public sealed class LearningCacheService
{
    private readonly string _filePath;
    private readonly object _lock = new();
    private Dictionary<string, int> _counts = new(StringComparer.OrdinalIgnoreCase);

    public LearningCacheService(IWebHostEnvironment env)
    {
        var dir = Path.Combine(env.ContentRootPath, "Data");
        Directory.CreateDirectory(dir);
        _filePath = Path.Combine(dir, "learning-cache.json");
        Load();
    }

    public void Learn(IEnumerable<string> tags)
    {
        lock (_lock)
        {
            foreach (var t in tags)
            {
                var tag = (t ?? "").Trim().ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(tag)) continue;

                _counts.TryGetValue(tag, out var c);
                _counts[tag] = c + 1;
            }
            Save();
        }
    }

    public List<string> GetTopTags(int n)
    {
        lock (_lock)
        {
            return _counts
                .OrderByDescending(x => x.Value)
                .Take(n)
                .Select(x => x.Key)
                .ToList();
        }
    }

    private void Load()
    {
        if (!File.Exists(_filePath)) return;

        try
        {
            var json = File.ReadAllText(_filePath);
            var data = JsonSerializer.Deserialize<Dictionary<string, int>>(json);
            if (data != null)
                _counts = new Dictionary<string, int>(data, StringComparer.OrdinalIgnoreCase);
        }
        catch { }
    }

    private void Save()
    {
        var json = JsonSerializer.Serialize(_counts, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }
}