using System.Diagnostics;

namespace UI.Handlers
{
    /// <summary>
    /// Logs every outgoing HTTP request: method, path, duration, and status code.
    /// </summary>
    public class ApiLoggingHandler : DelegatingHandler
    {
        private readonly ILogger<ApiLoggingHandler> _logger;

        public ApiLoggingHandler(ILogger<ApiLoggingHandler> logger)
        {
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var method = request.Method.Method;
            var uri = request.RequestUri?.PathAndQuery ?? request.RequestUri?.ToString() ?? "unknown";
            var startTime = DateTime.UtcNow;
            var sw = Stopwatch.StartNew();

            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                sw.Stop();

                _logger.LogInformation(
                    "[API] {Method} {Path} | Start: {Start:HH:mm:ss.fff} | Duration: {Duration}ms | Status: {StatusCode}",
                    method, uri, startTime, sw.ElapsedMilliseconds, (int)response.StatusCode);

                return response;
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger.LogWarning(
                    "[API] {Method} {Path} | Start: {Start:HH:mm:ss.fff} | Duration: {Duration}ms | FAILED: {Error}",
                    method, uri, startTime, sw.ElapsedMilliseconds, ex.Message);
                throw;
            }
        }
    }
}
