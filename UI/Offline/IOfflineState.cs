namespace UI.Offline
{
    /// <summary>
    /// Tracks whether the UI is in offline mode (API unreachable).
    /// </summary>
    public interface IOfflineState
    {
        bool IsOffline { get; }
        string? Reason { get; }
        void SetOffline(string? reason);
        void SetOnline();
    }
}
