using CvIa.Domain.Admin;
using CvIa.Infrastructure.Shared.Persistence;

namespace CvIa.Infrastructure.Admin.Persistence;

/// <summary>Le journal, en INSERT seul ; l'écriture est celle du dispatcher.</summary>
internal sealed class EfAdminAuditRepository(CvIaDbContext db) : IAdminAuditRepository
{
    public Task Add(AdminAuditEntry entry, CancellationToken cancellationToken)
    {
        db.AdminAuditEntries.Add(new AdminAuditEntryRecord
        {
            Id = entry.Id,
            ActorId = entry.ActorId,
            Action = entry.Action,
            TargetId = entry.TargetId,
            Reason = entry.Reason,
            OccurredAt = entry.OccurredAt,
        });
        db.AdminAuditChanges.AddRange(entry.Changes.Select(change => new AdminAuditChangeRecord
        {
            EntryId = entry.Id,
            Field = change.Field,
            Before = change.Before,
            After = change.After,
        }));
        return Task.CompletedTask;
    }
}