using Assignment1.Repositories.Interface;
using Assignment1.Services.Interface;

namespace Assignment1.Services.Imp
{
    public class AuditLogService : IAuditLogService
    {
        private readonly IAuditLogRepository _repo;

        public AuditLogService(IAuditLogRepository repo)
        {
            _repo = repo;
        }

        public async Task<object> GetAsync(
            string? entity,
            short? userId,
            DateTime? from,
            DateTime? to,
            int page,
            int pageSize)
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0 || pageSize > 200) pageSize = 20;

            var (total, items) = await _repo.QueryAsync(entity, userId, from, to, page, pageSize);

            return new
            {
                total,
                page,
                pageSize,
                items
            };
        }
    }

}
