using CvIa.Application.Shared;
using CvIa.Domain.Admin;

namespace CvIa.Application.Admin.Commands.RecordAdminAction;

public sealed class RecordAdminActionHandler(IAdminAuditRepository journal, IIdGenerator ids)
    : ICommandHandler<RecordAdminActionCommand, RecordAdminActionResponse>
{
    public async Task<RecordAdminActionResponse> Handle(RecordAdminActionCommand command, CancellationToken cancellationToken)
    {
        var entry = AdminAuditEntry.Record(
            ids.NewId(), command.ActorId, command.Action, command.TargetId, command.Changes, command.Reason, command.OccurredAt);
        await journal.Add(entry, cancellationToken);
        return new RecordAdminActionResponse(entry.Id, IsRecorded: true);
    }
}