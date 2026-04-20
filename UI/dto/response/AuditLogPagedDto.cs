namespace UI.dto.response
{
    public class AuditLogPagedDto
    {
        public int Total { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public List<AuditLogItemDto> Items { get; set; } = new();
    }
}
