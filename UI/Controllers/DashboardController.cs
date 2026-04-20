// =============================================================================
// File: Controllers/DashboardController.cs
// Purpose: Dashboard analytics with HttpClientFactory + Offline Cache fallback.
// =============================================================================

using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using UI.Apis;
using UI.Models;
using UI.Offline;
using UI.Services;

namespace UI.Controllers
{
    public class DashboardController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly OfflineCacheService _cache;
        private readonly IOfflineState _offlineState;
        private readonly IConfiguration _configuration;

        private const string CACHE_KEY = "dashboard";

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public DashboardController(
            IHttpClientFactory httpClientFactory,
            OfflineCacheService cache,
            IOfflineState offlineState,
            IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _cache = cache;
            _offlineState = offlineState;
            _configuration = configuration;
        }

        /// <summary>
        /// GET /Dashboard?from=yyyy-MM-dd&to=yyyy-MM-dd
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index(string? from, string? to)
        {
            DateTime dateTo = DateTime.Today;
            DateTime dateFrom = DateTime.Today.AddDays(-7);

            if (!string.IsNullOrWhiteSpace(from) && DateTime.TryParse(from, out var parsedFrom))
                dateFrom = parsedFrom;
            if (!string.IsNullOrWhiteSpace(to) && DateTime.TryParse(to, out var parsedTo))
                dateTo = parsedTo;

            var vm = new DashboardVm
            {
                From = dateFrom,
                To = dateTo
            };

            try
            {
                var client = _httpClientFactory.CreateClient("AnalyticsClient");

                var apiUrl = $"/api/analytics/dashboard"
                    + $"?from={dateFrom:yyyy-MM-ddTHH:mm:ss}"
                    + $"&to={dateTo:yyyy-MM-ddTHH:mm:ss}";

                var response = await client.GetAsync(apiUrl);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var apiResp = JsonSerializer.Deserialize<ApiResponse<DashboardDataDto>>(json, _jsonOpts);

                    if (apiResp?.Success == true && apiResp.Data != null)
                    {
                        MapToVm(vm, apiResp.Data);

                        // Cache the successful result
                        var ttl = _configuration.GetValue<int>("Cache:DashboardTtlSeconds", 120);
                        _cache.Save(CACHE_KEY, apiResp.Data, TimeSpan.FromSeconds(ttl));
                    }
                    else
                    {
                        ViewBag.Error = apiResp?.Message ?? "API returned success=false.";
                    }
                }
                else
                {
                    ViewBag.Error = $"Analytics API returned HTTP {(int)response.StatusCode}.";
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                // API unreachable → try offline cache
                if (_cache.TryGet<DashboardDataDto>(CACHE_KEY, out var cached) && cached != null)
                {
                    MapToVm(vm, cached);
                    ViewBag.Offline = true;
                    TempData["ToastType"] = "warning";
                    TempData["ToastMessage"] = "Showing cached data – API is offline.";
                }
                else
                {
                    ViewBag.Error = "Analytics API is offline and no cached data available.";
                    ViewBag.Offline = true;
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"Unexpected error: {ex.Message}";
            }

            return View(vm);
        }

        private static void MapToVm(DashboardVm vm, DashboardDataDto data)
        {
            vm.TotalActive = data.TotalActive;
            vm.TotalInactive = data.TotalInactive;
            vm.ByCategory = data.ByCategory?
                .Select(g => new GroupedStatVm { Key = g.Key, Count = g.Count })
                .ToList() ?? new List<GroupedStatVm>();
            vm.ByAuthor = data.ByAuthor?
                .Select(g => new GroupedStatVm { Key = g.Key, Count = g.Count })
                .ToList() ?? new List<GroupedStatVm>();
        }
    }

    // =========================================================================
    // Internal DTOs matching "data" object from Analytics API response
    // =========================================================================
    internal class DashboardDataDto
    {
        public int TotalActive { get; set; }
        public int TotalInactive { get; set; }
        public List<GroupedItemDto>? ByCategory { get; set; }
        public List<GroupedItemDto>? ByAuthor { get; set; }
    }

    internal class GroupedItemDto
    {
        public string Key { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
