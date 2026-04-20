using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Net.Http.Headers;

namespace UI.Apis
{
    public class ApiHelper
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        // SỬA nếu Core API chạy port khác
        private const string CORE_BASE = "http://localhost:5039";

        public static async Task<HttpResponseMessage> RequestApi(
            string url,
            string method,
            object? body,
            HttpContext httpContext)
        {
            // Call lần 1
            var resp1 = await SendOnce(url, method, body, httpContext);

            if (resp1.StatusCode != System.Net.HttpStatusCode.Unauthorized)
                return resp1;

            // 401 => thử refresh
            var ok = await TryRefreshToken(httpContext);
            if (!ok)
                return resp1;

            // retry 1 lần
            resp1.Dispose();
            return await SendOnce(url, method, body, httpContext);
        }

        private static async Task<HttpResponseMessage> SendOnce(
            string url,
            string method,
            object? body,
            HttpContext httpContext)
        {
            var request = new HttpRequestMessage(new HttpMethod(method), url);

            var accessToken = httpContext.Session.GetString("ACCESS_TOKEN");
            if (!string.IsNullOrEmpty(accessToken))
            {
                request.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }

            if (body != null && method != HttpMethod.Get.Method)
            {
                var json = JsonSerializer.Serialize(body);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            return await _httpClient.SendAsync(request);
        }

        private static async Task<bool> TryRefreshToken(HttpContext httpContext)
        {
            var refreshToken = httpContext.Session.GetString("REFRESH_TOKEN");
            if (string.IsNullOrWhiteSpace(refreshToken))
                return false;

            var refreshUrl = $"{CORE_BASE}/api/auth/refresh";

            var req = new HttpRequestMessage(HttpMethod.Post, refreshUrl);
            req.Content = new StringContent(
                JsonSerializer.Serialize(new { refreshToken }),
                Encoding.UTF8,
                "application/json"
            );

            var resp = await _httpClient.SendAsync(req);
            if (!resp.IsSuccessStatusCode)
                return false;

            var json = await resp.Content.ReadAsStringAsync();

            // { success: true, data: { accessToken: "...", refreshToken: "..." } }
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("success", out var sEl) || !sEl.GetBoolean())
                return false;

            if (!doc.RootElement.TryGetProperty("data", out var dataEl))
                return false;

            if (!dataEl.TryGetProperty("accessToken", out var atEl))
                return false;

            var newAccess = atEl.GetString();
            if (string.IsNullOrWhiteSpace(newAccess))
                return false;

            httpContext.Session.SetString("ACCESS_TOKEN", newAccess);

            // nếu backend trả refreshToken (có thể rotate hoặc giữ nguyên)
            if (dataEl.TryGetProperty("refreshToken", out var rtEl))
            {
                var newRefresh = rtEl.GetString();
                if (!string.IsNullOrWhiteSpace(newRefresh))
                    httpContext.Session.SetString("REFRESH_TOKEN", newRefresh);
            }

            return true;
        }
    }
}
