using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using UI.Apis;
using UI.dto.request;
using UI.dto.response;
using UI.Offline;
using UI.Services;

namespace UI.Controllers
{
    public class NewsArticleController : Controller
    {
        private readonly IAiApiService _aiService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly OfflineCacheService _cache;
        private readonly IOfflineState _offlineState;

        private const string CACHE_KEY = "news_list";

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public NewsArticleController(
            IAiApiService aiService,
            IHttpClientFactory httpClientFactory,
            OfflineCacheService cache,
            IOfflineState offlineState)
        {
            _aiService = aiService;
            _httpClientFactory = httpClientFactory;
            _cache = cache;
            _offlineState = offlineState;
        }

        // =================================================================
        // AI Tag Suggestion proxy endpoints
        // =================================================================

        [HttpPost]
        public async Task<IActionResult> SuggestTags([FromBody] SuggestTagsRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Content))
                return Json(new { success = false, message = "Content is required." });

            var result = await _aiService.SuggestTagsAsync(request.Content, HttpContext);
            if (!result.Success)
                return Json(new { success = false, message = result.ErrorMessage });

            return Json(new
            {
                success = true,
                data = result.Tags.Select(t => new { tag = t.Tag, confidence = t.Confidence })
            });
        }

        [HttpPost]
        public async Task<IActionResult> LearnTags([FromBody] LearnTagsRequest request)
        {
            if (request?.SelectedTags == null || request.SelectedTags.Count == 0)
                return Json(new { success = false, message = "No tags to learn." });

            var ok = await _aiService.LearnTagsAsync(request.SelectedTags, HttpContext);
            return Json(new { success = ok });
        }

        // =================================================================
        // CRUD Actions – now using IHttpClientFactory "CoreClient"
        // =================================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            NewsArticleResponseDto model,
            short CategoryId,
            List<int> TagIds)
        {
            if (CategoryId <= 0)
                ModelState.AddModelError("CategoryId", "Vui lòng chọn danh mục");

            if (!ModelState.IsValid)
            {
                await LoadCategoriesAndTags();
                return View(model);
            }

            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var updateDto = new UpdateNewArticleRequestDto
                {
                    NewsTitle = model.NewsTitle!,
                    Headline = model.Headline,
                    NewsContent = model.NewsContent,
                    NewsSource = model.NewsSource,
                    CategoryId = CategoryId,
                    TagIds = TagIds,
                    NewsStatus = model.NewsStatus
                };

                var response = await client.PutAsJsonAsync($"/api/newsarticles/{model.NewsArticleId}", updateDto);

                if (!response.IsSuccessStatusCode)
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    TempData["ToastType"] = "danger";
                    TempData["ToastMessage"] = $"Update failed: {ExtractApiMessage(errorBody, "Update failed")}";
                    await LoadCategoriesAndTags();
                    return View(model);
                }

                await TryLearnSelectedTags(TagIds);
                TempData["ToastType"] = "success";
                TempData["ToastMessage"] = "Article updated successfully!";
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                TempData["ToastType"] = "danger";
                TempData["ToastMessage"] = "Cannot connect to API. Please try again later.";
                await LoadCategoriesAndTags();
                return View(model);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.GetAsync($"/api/NewsArticles/{id}");

                if (!response.IsSuccessStatusCode)
                {
                    TempData["ToastType"] = "danger";
                    TempData["ToastMessage"] = "Cannot load news article";
                    return RedirectToAction(nameof(Index));
                }

                var json = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonSerializer.Deserialize<ApiResponse<NewsArticleResponseDto>>(json, _jsonOpts);

                if (apiResponse == null || !apiResponse.Success || apiResponse.Data == null)
                {
                    TempData["ToastType"] = "danger";
                    TempData["ToastMessage"] = apiResponse?.Message ?? "Error loading article";
                    return RedirectToAction(nameof(Index));
                }

                await LoadCategoriesAndTags();
                return View(apiResponse.Data);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                TempData["ToastType"] = "danger";
                TempData["ToastMessage"] = "API is offline. Cannot edit articles.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.DeleteAsync($"/api/NewsArticles/{id}");

                if (response.IsSuccessStatusCode)
                {
                    TempData["ToastType"] = "success";
                    TempData["ToastMessage"] = "Article deleted successfully!";
                }
                else
                {
                    TempData["ToastType"] = "danger";
                    TempData["ToastMessage"] = "Delete failed";
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                TempData["ToastType"] = "danger";
                TempData["ToastMessage"] = "API is offline. Cannot delete articles.";
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Create()
        {
            await LoadCategoriesAndTags();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(NewsArticleRequestDto dto)
        {
            if (!ModelState.IsValid)
            {
                await LoadCategoriesAndTags();
                return View(dto);
            }

            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.PostAsJsonAsync("/api/NewsArticles", dto);

                if (response.IsSuccessStatusCode)
                {
                    TempData["ToastType"] = "success";
                    TempData["ToastMessage"] = "Article created successfully!";

                    if (dto.TagIds != null && dto.TagIds.Count > 0)
                        await TryLearnSelectedTags(dto.TagIds);
                }
                else
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    TempData["ToastType"] = "danger";
                    TempData["ToastMessage"] = $"Create failed: {ExtractApiMessage(errorBody, "Create failed")}";
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                TempData["ToastType"] = "danger";
                TempData["ToastMessage"] = "API is offline. Cannot create articles.";
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// GET /NewsArticle?search=...&sortOrder=...&pageSize=...
        /// </summary>
        public async Task<IActionResult> Index(string? search, string? sortOrder, int pageSize = 10)
        {
            ViewBag.Search = search ?? "";
            ViewBag.SortOrder = sortOrder ?? "date_desc";
            ViewBag.PageSize = pageSize;

            List<NewsArticleResponseDto> articles = new();

            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.GetAsync("/odata/NewsArticles?$expand=Category,Tags");

                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized ||
                    response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                {
                    return RedirectToAction("Index", "Auth");
                }

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.Error = $"API returned HTTP {(int)response.StatusCode}. Please try again.";
                    return View(new List<NewsArticleResponseDto>());
                }

                var json = await response.Content.ReadAsStringAsync();
                articles = ParseArticlesResponse(json);

                // Cache for offline
                _cache.Save(CACHE_KEY, articles, TimeSpan.FromMinutes(10));
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                // Offline fallback
                if (_cache.TryGet<List<NewsArticleResponseDto>>(CACHE_KEY, out var cached) && cached != null)
                {
                    articles = cached;
                    ViewBag.Offline = true;
                    TempData["ToastType"] = "warning";
                    TempData["ToastMessage"] = "Showing cached articles – API is offline.";
                }
                else
                {
                    ViewBag.Error = "API is offline and no cached data available.";
                    ViewBag.Offline = true;
                    return View(new List<NewsArticleResponseDto>());
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"Error loading articles: {ex.Message}";
                return View(new List<NewsArticleResponseDto>());
            }

            // Client-side filtering
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.ToLower();
                articles = articles.Where(a =>
                    (a.NewsTitle != null && a.NewsTitle.ToLower().Contains(s)) ||
                    (a.Headline != null && a.Headline.ToLower().Contains(s))
                ).ToList();
            }

            // Sorting
            articles = (sortOrder ?? "date_desc") switch
            {
                "date_asc" => articles.OrderBy(a => a.CreatedDate).ToList(),
                "title_asc" => articles.OrderBy(a => a.NewsTitle).ToList(),
                _ => articles.OrderByDescending(a => a.CreatedDate).ToList()
            };

            return View(articles);
        }

        [HttpGet]
        public async Task<IActionResult> GetArticles()
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.GetAsync("/odata/NewsArticles?$expand=Category,Tags");
                var json = await response.Content.ReadAsStringAsync();
                return Content(json, "application/json");
            }
            catch
            {
                return StatusCode(503, "{\"success\":false,\"message\":\"API is offline\"}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> ProxyDuplicate(string id)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.PostAsync($"/api/newsarticles/{id}/duplicate", null);
                var json = await response.Content.ReadAsStringAsync();
                return Content(json, "application/json");
            }
            catch
            {
                return StatusCode(503, "{\"success\":false,\"message\":\"API is offline\"}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> ProxyDelete(string id)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.DeleteAsync($"/api/newsarticles/{id}");
                var json = await response.Content.ReadAsStringAsync();
                return Content(json, "application/json");
            }
            catch
            {
                return StatusCode(503, "{\"success\":false,\"message\":\"API is offline\"}");
            }
        }

        // ── Helpers ──

        private List<NewsArticleResponseDto> ParseArticlesResponse(string json)
        {
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("value", out var valueEl))
            {
                var odataItems = JsonSerializer.Deserialize<List<ODataNewsArticleDto>>(
                    valueEl.GetRawText(), _jsonOpts) ?? new();

                return odataItems.Select(a => new NewsArticleResponseDto
                {
                    NewsArticleId = a.NewsArticleId ?? "",
                    NewsTitle = a.NewsTitle,
                    Headline = a.Headline ?? "",
                    NewsContent = a.NewsContent,
                    NewsSource = a.NewsSource,
                    CreatedDate = a.CreatedDate,
                    ModifiedDate = a.ModifiedDate,
                    NewsStatus = a.NewsStatus,
                    CategoryName = a.Category?.CategoryName ?? "N/A",
                    CategoryId = a.Category?.CategoryId
                }).ToList();
            }
            else if (doc.RootElement.TryGetProperty("success", out _))
            {
                var apiResp = JsonSerializer.Deserialize<ApiResponse<List<NewsArticleResponseDto>>>(json, _jsonOpts);
                if (apiResp?.Success == true && apiResp.Data != null)
                    return apiResp.Data;
            }

            return new List<NewsArticleResponseDto>();
        }

        private async Task LoadCategoriesAndTags()
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");

                var cateResponse = await client.GetAsync("/api/category");
                if (cateResponse.IsSuccessStatusCode)
                {
                    var cateJson = await cateResponse.Content.ReadAsStringAsync();
                    var cateData = JsonSerializer.Deserialize<ApiResponse<List<CategoryResponseDto>>>(cateJson, _jsonOpts);
                    ViewBag.Categories = cateData?.Data ?? new List<CategoryResponseDto>();
                }
                else
                {
                    ViewBag.Categories = new List<CategoryResponseDto>();
                }

                var tagResponse = await client.GetAsync("/api/tag");
                if (tagResponse.IsSuccessStatusCode)
                {
                    var tagJson = await tagResponse.Content.ReadAsStringAsync();
                    var tagData = JsonSerializer.Deserialize<ApiResponse<List<TagResponseDto>>>(tagJson, _jsonOpts);
                    ViewBag.Tags = tagData?.Data ?? new List<TagResponseDto>();
                }
                else
                {
                    ViewBag.Tags = new List<TagResponseDto>();
                }
            }
            catch
            {
                ViewBag.Categories = new List<CategoryResponseDto>();
                ViewBag.Tags = new List<TagResponseDto>();
            }
        }

        private async Task TryLearnSelectedTags(List<int>? tagIds)
        {
            if (tagIds == null || tagIds.Count == 0) return;
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var tagResponse = await client.GetAsync("/api/tag");

                if (tagResponse.IsSuccessStatusCode)
                {
                    var json = await tagResponse.Content.ReadAsStringAsync();
                    var tagData = JsonSerializer.Deserialize<ApiResponse<List<TagResponseDto>>>(json, _jsonOpts);

                    if (tagData?.Data != null)
                    {
                        var tagNames = tagData.Data
                            .Where(t => tagIds.Contains(t.TagId) && !string.IsNullOrEmpty(t.TagName))
                            .Select(t => t.TagName!)
                            .ToList();

                        if (tagNames.Count > 0)
                            await _aiService.LearnTagsAsync(tagNames, HttpContext);
                    }
                }
            }
            catch { /* Best effort */ }
        }

        private static string ExtractApiMessage(string jsonBody, string fallback)
        {
            try
            {
                using var doc = JsonDocument.Parse(jsonBody);
                if (doc.RootElement.TryGetProperty("message", out var msg))
                    return msg.GetString() ?? fallback;
            }
            catch { }
            return fallback;
        }
    }

    // ── Request DTOs for AI proxy endpoints ──
    public class SuggestTagsRequest
    {
        public string? Content { get; set; }
    }

    public class LearnTagsRequest
    {
        public List<string> SelectedTags { get; set; } = new();
    }
}
