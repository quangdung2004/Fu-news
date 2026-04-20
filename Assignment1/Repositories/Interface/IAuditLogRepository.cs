using Assignment1.Models;

namespace Assignment1.Repositories.Interface
{
    public interface IAuditLogRepository
    {
        Task<(int total, List<AuditLog> items)> QueryAsync(
            string? entity,
            short? userId,
            DateTime? from,
            DateTime? to,
            int page,
            int pageSize);
    }

}
