using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using UI.Apis;
using UI.dto.request;
using UI.dto.response;

namespace UI.Controllers
{
    public class AuthController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        private static readonly JsonSerializerOptions _jsonOpts = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public AuthController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login([FromForm] LoginRequestDto requestDto)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.PostAsJsonAsync("/api/auth/login", requestDto);

                if (!response.IsSuccessStatusCode)
                {
                    TempData["ToastType"] = "danger";
                    TempData["ToastMessage"] = "Login failed. Please check your credentials.";
                    ModelState.AddModelError("", "Login failed");
                    return View("Index", requestDto);
                }

                var json = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonSerializer.Deserialize<ApiResponse<LoginResponseDto>>(json, _jsonOpts);

                if (apiResponse == null || !apiResponse.Success || apiResponse.Data == null)
                {
                    TempData["ToastType"] = "danger";
                    TempData["ToastMessage"] = apiResponse?.Message ?? "Login error";
                    ModelState.AddModelError("", apiResponse?.Message ?? "Login error");
                    return View("Index", requestDto);
                }

                HttpContext.Session.SetString("ACCESS_TOKEN", apiResponse.Data.AccessToken);
                HttpContext.Session.SetString("REFRESH_TOKEN", apiResponse.Data.RefreshToken);

                TempData["ToastType"] = "success";
                TempData["ToastMessage"] = "Welcome back! Login successful.";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                TempData["ToastType"] = "danger";
                TempData["ToastMessage"] = "Cannot connect to the server. Please try again later.";
                ModelState.AddModelError("", "Server unavailable");
                return View("Index", requestDto);
            }
        }

        public async Task<IActionResult> Logout()
        {
            try
            {
                var refreshToken = HttpContext.Session.GetString("REFRESH_TOKEN");
                if (!string.IsNullOrWhiteSpace(refreshToken))
                {
                    var client = _httpClientFactory.CreateClient("CoreClient");
                    await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken });
                }
            }
            catch { /* Best effort */ }

            HttpContext.Session.Remove("ACCESS_TOKEN");
            HttpContext.Session.Remove("REFRESH_TOKEN");

            TempData["ToastType"] = "success";
            TempData["ToastMessage"] = "You have been logged out.";
            return RedirectToAction("Index", "Home");
        }
    }
}
