using CvIa.Domain.Admin.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Admin;

/// <summary>UC-073 : une ligne du journal d'administration, immuable.</summary>
public sealed class AdminAuditEntry : AggregateRoot
{
    public const int MaxTargetIdLength = 64;
    public const int MaxChanges = 20;
    public const int MaxFieldLength = 40;
    public const int MaxValueLength = 200;
    public const int MaxReasonLength = 500;

    private AdminAuditEntry(
        Guid id, Guid? actorId, string action, string targetId, IReadOnlyList<AuditedChange> changes, string? reason, DateTimeOffset occurredAt)
        : base(id)
    {
        ActorId = actorId;
        Action = action;
        TargetId = targetId;
        Changes = changes;
        Reason = reason;
        OccurredAt = occurredAt;
    }

    /// <summary>L'admin ; <c>null</c> pour l'exploitant.</summary>
    public Guid? ActorId { get; }

    public string Action { get; }

    public string TargetId { get; }

    public IReadOnlyList<AuditedChange> Changes { get; }

    public string? Reason { get; }

    public DateTimeOffset OccurredAt { get; }

    public static AdminAuditEntry Record(
        Guid id, Guid? actorId, string action, string targetId, IReadOnlyList<AuditedChange> changes, string? reason, DateTimeOffset occurredAt)
    {
        ArgumentNullException.ThrowIfNull(changes);
        if (!AdminAuditActions.All.Contains(action)
            || targetId.Length > MaxTargetIdLength
            || changes.Count > MaxChanges
            || changes.Select(change => change.Field).Distinct(StringComparer.Ordinal).Count() != changes.Count
            || changes.Any(change => change.Field.Length > MaxFieldLength
                || change.Before?.Length > MaxValueLength
                || change.After?.Length > MaxValueLength)
            || reason?.Length > MaxReasonLength)
        {
            throw new AdminAuditEntryInvalid();
        }

        return new AdminAuditEntry(id, actorId, action, targetId, [.. changes], reason, occurredAt);
    }
}