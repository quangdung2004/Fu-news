using AnalyticsApi.Dtos;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace AnalyticsApi.Services
{
    public class AnalyticsService
    {
        private readonly CoreApiClient _core;
        private readonly IMemoryCache _cache;
        private readonly IConfiguration _config;
        private readonly ILogger<AnalyticsService> _logger;

        public AnalyticsService(
            CoreApiClient core,
            IMemoryCache cache,
            IConfiguration config,
            ILogger<AnalyticsService> logger)
        {
            _core = core;
            _cache = cache;
            _config = config;
            _logger = logger;
        }

        private static string CacheKey(DateTime? from, DateTime? to)
        {
            var f = from?.ToString("yyyyMMdd") ?? "null";
            var t = to?.ToString("yyyyMMdd") ?? "null";
            return $"dashboard:{f}:{t}";
        }

        public async Task<ReportResponseDto> GetDashboardAsync(DateTime? from, DateTime? to)
        {
            var key = CacheKey(from, to);

            // ===== CACHE HIT =====
            if (_cache.TryGetValue(key, out ReportResponseDto? cached) && cached != null)
            {
                _logger.LogInformation("CACHE HIT for key: {Key}", key);
                return cached;
            }

            // ===== CACHE MISS =====
            _logger.LogWarning("CACHE MISS for key: {Key} - Calling Core API", key);

            var url = $"/api/report?startDate={from:O}&endDate={to:O}";
            var resp = await _core.GetAsync<ApiResponse<ReportResponseDto>>(url);

            if (!resp.Success)
                throw new Exception(resp.Message ?? "Core report failed");

            var data = resp.Data ?? new ReportResponseDto();

            var ttlSeconds = _config.GetValue<int>("Cache:DashboardTtlSeconds", 300);

            _cache.Set(key, data, TimeSpan.FromSeconds(ttlSeconds));

            _logger.LogInformation(
                "CACHE SET for key: {Key} | TTL: {TTL}s | Active: {Active} | Inactive: {Inactive}",
                key,
                ttlSeconds,
                data.TotalActive,
                data.TotalInactive
            );

            return data;
        }

        // Worker gọi hàm này để warm cache
        public Task<ReportResponseDto> WarmDashboardAsync(DateTime from, DateTime to)
        {
            _logger.LogInformation("WARM CACHE triggered for range {From} -> {To}", from, to);
            return GetDashboardAsync(from, to);
        }
    }
}