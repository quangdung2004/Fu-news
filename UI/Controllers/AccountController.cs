using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace UI.Controllers
{
    public class AccountController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public AccountController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public IActionResult Index() => View();
        public IActionResult Profile() => View();

        private string EnsureJsonBody(string json, HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode && string.IsNullOrWhiteSpace(json))
            {
                var code = (int)response.StatusCode;
                return $"{{\"success\":false,\"message\":\"API returned {code} {response.ReasonPhrase}\"}}";
            }
            return json;
        }

        private async Task<IActionResult> ProxyGet(string path)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.GetAsync(path);
                var json = await response.Content.ReadAsStringAsync();
                Response.StatusCode = (int)response.StatusCode;
                return Content(EnsureJsonBody(json, response), "application/json");
            }
            catch
            {
                return StatusCode(503, "{\"success\":false,\"message\":\"API is offline\"}");
            }
        }

        [HttpGet]
        public Task<IActionResult> ApiList() => ProxyGet("/api/accounts");

        [HttpGet]
        public Task<IActionResult> ApiDetail(int id) => ProxyGet($"/api/accounts/{id}");

        [HttpGet]
        public Task<IActionResult> ApiMe() => ProxyGet("/api/accounts/me");

        [HttpPost]
        public async Task<IActionResult> ApiCreate([FromBody] JsonElement body)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.PostAsJsonAsync("/api/accounts", body);
                var json = await response.Content.ReadAsStringAsync();
                Response.StatusCode = (int)response.StatusCode;
                return Content(EnsureJsonBody(json, response), "application/json");
            }
            catch
            {
                return StatusCode(503, "{\"success\":false,\"message\":\"API is offline\"}");
            }
        }

        [HttpPut]
        public async Task<IActionResult> ApiUpdate([FromBody] JsonElement body)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.PutAsJsonAsync("/api/accounts", body);
                var json = await response.Content.ReadAsStringAsync();
                Response.StatusCode = (int)response.StatusCode;
                return Content(EnsureJsonBody(json, response), "application/json");
            }
            catch
            {
                return StatusCode(503, "{\"success\":false,\"message\":\"API is offline\"}");
            }
        }

        [HttpDelete]
        public async Task<IActionResult> ApiDelete(int id)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.DeleteAsync($"/api/accounts/{id}");
                var json = await response.Content.ReadAsStringAsync();
                Response.StatusCode = (int)response.StatusCode;
                return Content(EnsureJsonBody(json, response), "application/json");
            }
            catch
            {
                return StatusCode(503, "{\"success\":false,\"message\":\"API is offline\"}");
            }
        }

        [HttpPut]
        public async Task<IActionResult> ApiUpdateProfile([FromBody] JsonElement body)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.PutAsJsonAsync("/api/accounts/me/profile", body);
                var json = await response.Content.ReadAsStringAsync();
                Response.StatusCode = (int)response.StatusCode;
                return Content(EnsureJsonBody(json, response), "application/json");
            }
            catch
            {
                return StatusCode(503, "{\"success\":false,\"message\":\"API is offline\"}");
            }
        }

        [HttpPost]
        public async Task<IActionResult> ApiChangePassword([FromBody] JsonElement body)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CoreClient");
                var response = await client.PostAsJsonAsync("/api/accounts/me/change-password", body);
                var json = await response.Content.ReadAsStringAsync();
                Response.StatusCode = (int)response.StatusCode;
                return Content(EnsureJsonBody(json, response), "application/json");
            }
            catch
            {
                return StatusCode(503, "{\"success\":false,\"message\":\"API is offline\"}");
            }
        }
    }
}
