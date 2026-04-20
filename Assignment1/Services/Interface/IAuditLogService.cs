namespace Assignment1.Services.Interface
{
    public interface IAuditLogService
    {
        Task<object> GetAsync(
            string? entity,
            short? userId,
            DateTime? from,
            DateTime? to,
            int page,
            int pageSize);
    }

}
