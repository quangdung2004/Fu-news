using Microsoft.AspNetCore.Mvc;

namespace UI.Controllers
{
    public class ReportController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public ReportController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public IActionResult Index() => View();

        [HttpGet]
        public async Task<IActionResult> ApiData(string? startDate, string? endDate)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var url = "/api/report";
                var queryParts = new List<string>();
                if (!string.IsNullOrWhiteSpace(startDate))
                    queryParts.Add($"startDate={Uri.EscapeDataString(startDate)}");
                if (!string.IsNullOrWhiteSpace(endDate))
                    queryParts.Add($"endDate={Uri.EscapeDataString(endDate)}");
                if (queryParts.Count > 0)
                    url += "?" + string.Join("&", queryParts);

                var response = await client.GetAsync(url);
                var json = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    var statusCode = (int)response.StatusCode;
                    var errorJson = string.IsNullOrWhiteSpace(json)
                        ? $"{{\"success\":false,\"message\":\"API returned {statusCode} {response.ReasonPhrase}\"}}"
                        : json;
                    Response.StatusCode = statusCode;
                    return Content(errorJson, "application/json");
                }

                return Content(json, "application/json");
            }
            catch
            {
                return StatusCode(503, "{\"success\":false,\"message\":\"API is offline\"}");
            }
        }

        [HttpGet]
        public async Task<IActionResult> ApiExcel(string? startDate, string? endDate)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var url = "/api/report/excel";
                var queryParts = new List<string>();
                if (!string.IsNullOrWhiteSpace(startDate))
                    queryParts.Add($"startDate={Uri.EscapeDataString(startDate)}");
                if (!string.IsNullOrWhiteSpace(endDate))
                    queryParts.Add($"endDate={Uri.EscapeDataString(endDate)}");
                if (queryParts.Count > 0)
                    url += "?" + string.Join("&", queryParts);

                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                    return StatusCode((int)response.StatusCode, "Download failed");

                var bytes = await response.Content.ReadAsByteArrayAsync();
                return File(bytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"Report_{DateTime.Now:yyyyMMdd}.xlsx");
            }
            catch
            {
                TempData["ToastType"] = "danger";
                TempData["ToastMessage"] = "API is offline. Cannot export report.";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
