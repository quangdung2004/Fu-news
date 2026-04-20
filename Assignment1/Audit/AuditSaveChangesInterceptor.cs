using Assignment1.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Assignment1.Audit;

public class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly IHttpContextAccessor _http;

    private static readonly JsonSerializerOptions JsonOpt = new()
    {
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        WriteIndented = false
    };

    public AuditSaveChangesInterceptor(IHttpContextAccessor http)
    {
        _http = http;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var db = eventData.Context;
        if (db == null) return base.SavingChangesAsync(eventData, result, cancellationToken);

        // Lấy user hiện tại từ JWT
        short? userId = null;
        string? email = null;

        var user = _http.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated == true)
        {
            var idStr = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (short.TryParse(idStr, out var sid)) userId = sid;
            email = user.FindFirstValue(ClaimTypes.Email);
        }

        // Snapshot entries trước khi save
        var entries = db.ChangeTracker.Entries()
            .Where(e =>
                e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                && e.Entity is not AuditLog
                && e.Metadata.ClrType.Name != nameof(RefreshToken) // optional: khỏi log refresh token
            )
            .ToList();

        if (entries.Count == 0) return base.SavingChangesAsync(eventData, result, cancellationToken);

        var logs = new List<AuditLog>();

        foreach (var entry in entries)
        {
            var entityName = entry.Metadata.ClrType.Name;

            string action = entry.State switch
            {
                EntityState.Added => "CREATE",
                EntityState.Modified => "UPDATE",
                EntityState.Deleted => "DELETE",
                _ => "UNKNOWN"
            };

            string? beforeJson = null;
            string? afterJson = null;

            if (entry.State == EntityState.Added)
            {
                afterJson = JsonSerializer.Serialize(entry.CurrentValues.ToObject(), JsonOpt);
            }
            else if (entry.State == EntityState.Deleted)
            {
                beforeJson = JsonSerializer.Serialize(entry.OriginalValues.ToObject(), JsonOpt);
            }
            else if (entry.State == EntityState.Modified)
            {
                beforeJson = JsonSerializer.Serialize(entry.OriginalValues.ToObject(), JsonOpt);
                afterJson = JsonSerializer.Serialize(entry.CurrentValues.ToObject(), JsonOpt);
            }

            logs.Add(new AuditLog
            {
                UserId = userId,
                UserEmail = email,
                Action = action,
                Entity = entityName,
                BeforeJson = beforeJson,
                AfterJson = afterJson,
                CreatedAt = DateTime.UtcNow
            });
        }

        db.Set<AuditLog>().AddRange(logs);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
