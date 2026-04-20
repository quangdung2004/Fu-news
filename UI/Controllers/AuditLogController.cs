using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using UI.Apis;
using UI.dto.response;
using UI.Models;

namespace UI.Controllers
{
    public class AuditLogController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public AuditLogController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? entity, string? userId, string? from, string? to,
            int page = 1, int pageSize = 20)
        {
            var vm = new AuditLogViewModel
            {
                Entity = entity,
                UserId = userId,
                From = from,
                To = to,
                Page = page,
                PageSize = pageSize
            };

            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");

                var queryParts = new List<string> { $"page={page}", $"pageSize={pageSize}" };
                if (!string.IsNullOrWhiteSpace(entity))
                    queryParts.Add($"entity={Uri.EscapeDataString(entity)}");
                if (!string.IsNullOrWhiteSpace(userId))
                    queryParts.Add($"userId={Uri.EscapeDataString(userId)}");
                if (!string.IsNullOrWhiteSpace(from))
                    queryParts.Add($"from={Uri.EscapeDataString(from)}");
                if (!string.IsNullOrWhiteSpace(to))
                    queryParts.Add($"to={Uri.EscapeDataString(to)}");

                var url = $"/api/auditlog?{string.Join("&", queryParts)}";
                var response = await client.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var apiResp = JsonSerializer.Deserialize<ApiResponse<AuditLogPagedDto>>(json, _jsonOpts);

                    if (apiResp?.Success == true && apiResp.Data != null)
                    {
                        var data = apiResp.Data;
                        vm.Total = data.Total;
                        vm.Page = data.Page;
                        vm.PageSize = data.PageSize;

                        vm.Items = data.Items.Select(i => new AuditLogRowViewModel
                        {
                            Id = i.Id,
                            UserId = i.UserId,
                            UserEmail = i.UserEmail ?? "",
                            Action = i.Action ?? "",
                            Entity = i.Entity ?? "",
                            BeforeJson = FormatJson(i.BeforeJson),
                            AfterJson = FormatJson(i.AfterJson),
                            CreatedAt = i.CreatedAt
                        }).ToList();
                    }
                }
                else
                {
                    TempData["ToastType"] = "danger";
                    TempData["ToastMessage"] = "Failed to load audit logs.";
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                TempData["ToastType"] = "danger";
                TempData["ToastMessage"] = "API is offline. Audit logs unavailable.";
            }

            return View(vm);
        }

        private static string FormatJson(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "(empty)";
            try
            {
                using var doc = JsonDocument.Parse(raw);
                return JsonSerializer.Serialize(doc.RootElement,
                    new JsonSerializerOptions { WriteIndented = true });
            }
            catch { return raw; }
        }
    }
}
