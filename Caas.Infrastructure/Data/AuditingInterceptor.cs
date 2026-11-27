using Caas.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Caas.Infrastructure.Data;

/// <summary>Stamps audit timestamps and turns deletes of <see cref="ISoftDeletable"/> entities into soft deletes.</summary>
public sealed class AuditingInterceptor(TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ApplyAuditRules(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        ApplyAuditRules(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void ApplyAuditRules(DbContext? context)
    {
        if (context is null) return;

        var now = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry is { State: EntityState.Deleted, Entity: ISoftDeletable softDeletable })
            {
                entry.State = EntityState.Modified;
                softDeletable.DeletedAt = now;
            }

            if (entry.Entity is not IAuditable auditable) continue;

            if (entry.State == EntityState.Added && auditable.CreatedAt == default)
                auditable.CreatedAt = now;
            else if (entry.State == EntityState.Modified)
                auditable.UpdatedAt = now;
        }
    }
}
