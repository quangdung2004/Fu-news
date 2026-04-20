namespace UI.dto.response
{
    public class AuditLogItemDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? UserEmail { get; set; }
        public string? Action { get; set; }
        public string? Entity { get; set; }
        public string? BeforeJson { get; set; }
        public string? AfterJson { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
