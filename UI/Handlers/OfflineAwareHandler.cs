using UI.Offline;

namespace UI.Handlers
{
    /// <summary>
    /// Catches HttpRequestException and TaskCanceledException (timeout) to set
    /// the application into offline mode. On successful response, sets online.
    /// </summary>
    public class OfflineAwareHandler : DelegatingHandler
    {
        private readonly IOfflineState _offlineState;
        private readonly ILogger<OfflineAwareHandler> _logger;

        public OfflineAwareHandler(IOfflineState offlineState, ILogger<OfflineAwareHandler> logger)
        {
            _offlineState = offlineState;
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                // Got a response → API is reachable
                _offlineState.SetOnline();
                return response;
            }
            catch (HttpRequestException ex)
            {
                _offlineState.SetOffline($"API unreachable: {ex.Message}");
                _logger.LogWarning(ex, "[Offline] API unreachable – entering offline mode");
                throw;
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                // Timeout (not user-initiated cancellation)
                _offlineState.SetOffline("API request timed out");
                _logger.LogWarning(ex, "[Offline] API timeout – entering offline mode");
                throw;
            }
        }
    }
}
