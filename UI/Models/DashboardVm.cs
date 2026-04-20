// =============================================================================
// File: Models/DashboardVm.cs
// Purpose: ViewModel for Dashboard analytics page
// =============================================================================

namespace UI.Models
{
    /// <summary>
    /// ViewModel passed to the Dashboard/Index view.
    /// Contains KPI totals and grouped statistics for charts.
    /// </summary>
    public class DashboardVm
    {
        // ── KPI totals ──
        public int TotalActive { get; set; }
        public int TotalInactive { get; set; }

        // ── Grouped statistics for charts ──
        public List<GroupedStatVm> ByCategory { get; set; } = new();
        public List<GroupedStatVm> ByAuthor { get; set; } = new();

        // ── Date filter values (for repopulating the form) ──
        public DateTime From { get; set; }
        public DateTime To { get; set; }
    }

    /// <summary>
    /// A single key-count pair used in ByCategory and ByAuthor lists.
    /// </summary>
    public class GroupedStatVm
    {
        public string Key { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
