using Assignment1.Models;
using Assignment1.Repositories.Interface;
using Microsoft.EntityFrameworkCore;

namespace Assignment1.Repositories.Imp
{
    public class AuditLogRepository : IAuditLogRepository
    {
        private readonly FunewsManagementContext _db;

        public AuditLogRepository(FunewsManagementContext db)
        {
            _db = db;
        }

        public async Task<(int total, List<AuditLog> items)> QueryAsync(
            string? entity,
            short? userId,
            DateTime? from,
            DateTime? to,
            int page,
            int pageSize)
        {
            var q = _db.AuditLogs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(entity))
                q = q.Where(x => x.Entity == entity);

            if (userId.HasValue)
                q = q.Where(x => x.UserId == userId);

            if (from.HasValue)
                q = q.Where(x => x.CreatedAt >= from.Value);

            if (to.HasValue)
                q = q.Where(x => x.CreatedAt <= to.Value);

            var total = await q.CountAsync();

            var items = await q
                .OrderByDescending(x => x.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (total, items);
        }
    }

}
