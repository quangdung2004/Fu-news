using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace UI.Services
{
    /// <summary>
    /// Provides in-memory cache with JSON file fallback for offline mode.
    /// On Save: writes to IMemoryCache + persists to App_Data/{key}.json.
    /// On TryGet: reads from IMemoryCache first, then falls back to JSON file.
    /// </summary>
    public class OfflineCacheService
    {
        private readonly IMemoryCache _cache;
        private readonly string _dataDir;
        private readonly ILogger<OfflineCacheService> _logger;

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public OfflineCacheService(
            IMemoryCache cache,
            IWebHostEnvironment env,
            ILogger<OfflineCacheService> logger)
        {
            _cache = cache;
            _logger = logger;
            _dataDir = Path.Combine(env.ContentRootPath, "App_Data");

            if (!Directory.Exists(_dataDir))
                Directory.CreateDirectory(_dataDir);
        }

        /// <summary>
        /// Saves data to both in-memory cache and a JSON file fallback.
        /// </summary>
        public void Save<T>(string key, T data, TimeSpan ttl)
        {
            // In-memory
            _cache.Set(key, data, ttl);

            // Persist to file for cold-start offline scenarios
            try
            {
                var filePath = Path.Combine(_dataDir, $"{SanitizeFileName(key)}.json");
                var json = JsonSerializer.Serialize(data, _jsonOpts);
                File.WriteAllText(filePath, json);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[OfflineCache] Failed to persist '{Key}' to file", key);
            }
        }

        /// <summary>
        /// Tries to get data from in-memory cache, then falls back to JSON file.
        /// </summary>
        public bool TryGet<T>(string key, out T? data)
        {
            // Try in-memory first
            if (_cache.TryGetValue(key, out T? cached) && cached != null)
            {
                data = cached;
                return true;
            }

            // Fallback to JSON file
            try
            {
                var filePath = Path.Combine(_dataDir, $"{SanitizeFileName(key)}.json");
                if (File.Exists(filePath))
                {
                    var json = File.ReadAllText(filePath);
                    data = JsonSerializer.Deserialize<T>(json, _jsonOpts);
                    return data != null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[OfflineCache] Failed to read '{Key}' from file", key);
            }

            data = default;
            return false;
        }

        private static string SanitizeFileName(string key)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
                key = key.Replace(c, '_');
            return key;
        }
    }
}
