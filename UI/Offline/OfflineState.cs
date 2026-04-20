namespace UI.Offline
{
    /// <summary>
    /// Thread-safe singleton that tracks offline/online state for the UI.
    /// Registered as Singleton in DI so all handlers/controllers share the same state.
    /// </summary>
    public class OfflineState : IOfflineState
    {
        private volatile bool _isOffline;
        private string? _reason;
        private readonly object _lock = new();

        public bool IsOffline => _isOffline;
        public string? Reason => _reason;

        public void SetOffline(string? reason)
        {
            lock (_lock)
            {
                _isOffline = true;
                _reason = reason ?? "API is unreachable";
            }
        }

        public void SetOnline()
        {
            lock (_lock)
            {
                _isOffline = false;
                _reason = null;
            }
        }
    }
}
