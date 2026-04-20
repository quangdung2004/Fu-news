namespace UI.Models
{
    public class AuditLogViewModel
    {
        // ── Filter fields ──
        public string? Entity { get; set; }
        public string? UserId { get; set; }
        public string? From { get; set; }
        public string? To { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;

        // ── Result ──
        public int Total { get; set; }
        public List<AuditLogRowViewModel> Items { get; set; } = new();

        // ── Helpers for pagination ──
        public int TotalPages => PageSize > 0
            ? (int)Math.Ceiling((double)Total / PageSize)
            : 1;
        public bool HasPrev => Page > 1;
        public bool HasNext => Page < TotalPages;

        // ── Dropdown options ──
        public static readonly string[] EntityOptions =
        {
            "", "Category", "Tag", "NewsArticle", "SystemAccount"
        };

        public static readonly int[] PageSizeOptions = { 10, 20, 50, 100 };
    }

    public class AuditLogRowViewModel
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserEmail { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Entity { get; set; } = string.Empty;
        public string BeforeJson { get; set; } = string.Empty;
        public string AfterJson { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Returns Bootstrap badge CSS class based on the action type.
        /// </summary>
        public string ActionBadgeClass => Action?.ToUpper() switch
        {
            "CREATE" => "bg-success",
            "UPDATE" => "bg-warning text-dark",
            "DELETE" => "bg-danger",
            _ => "bg-secondary"
        };
    }
}
