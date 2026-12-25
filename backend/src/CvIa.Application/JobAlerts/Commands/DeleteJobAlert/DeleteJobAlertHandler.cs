using CvIa.Application.Shared;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobAlerts.Errors;

namespace CvIa.Application.JobAlerts.Commands.DeleteJobAlert;

public sealed class DeleteJobAlertHandler(IJobAlertRepository alerts) : ICommandHandler<DeleteJobAlertCommand, DeleteJobAlertResponse>
{
    public async Task<DeleteJobAlertResponse> Handle(DeleteJobAlertCommand command, CancellationToken cancellationToken)
    {
        var alert = await alerts.FindOfOwner(command.UserId, command.AlertId, cancellationToken) ?? throw new JobAlertNotFound();
        await alerts.Delete(alert, cancellationToken);
        return new DeleteJobAlertResponse(alert.Id);
    }
}