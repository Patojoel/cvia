using CvIa.Application.Shared;
using CvIa.Domain.Shared;

namespace CvIa.Application.Admin.Commands.RecordAdminAction;

/// <summary>UC-073 : inscrire une action au journal, dans la transaction de l'action.</summary>
public sealed record RecordAdminActionCommand(
    Guid? ActorId, string Action, string TargetId, IReadOnlyList<AuditedChange> Changes, string? Reason, DateTimeOffset OccurredAt)
    : ICommand<RecordAdminActionResponse>;