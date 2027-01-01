using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobAlerts.Commands.SaveJobAlert;

/// <summary>UC-103 : sans CV global, une annonce ne se compare à rien (404) ; 3 alertes au plus (R2).</summary>
public sealed class SaveJobAlertHandler(
    IJobAlertRepository alerts, IJobSearchRepository searches, IJobSearchCvReader cvs, TimeProvider clock)
    : ICommandHandler<SaveJobAlertCommand, SaveJobAlertResponse>
{
    public async Task<SaveJobAlertResponse> Handle(SaveJobAlertCommand command, CancellationToken cancellationToken)
    {
        var criteria = new JobAlertCriteria(command.Job, command.Town, command.ContractType, command.MinLevel);
        // Des demandes simultanées compteraient chacune la même place libre.
        await searches.LockAccount(command.UserId, cancellationToken);
        var alert = await alerts.FindOfOwner(command.UserId, command.AlertId, cancellationToken);
        if (alert is null)
        {
            _ = await cvs.Find(command.UserId, tailoredCvId: null, cancellationToken) ?? throw new GlobalCvNotFound();
            var existing = await alerts.ListOfOwner(command.UserId, cancellationToken);
            alert = JobAlert.Create(command.AlertId, command.UserId, criteria, existing.Count, clock.GetUtcNow());
        }
        else
        {
            alert.Change(criteria);
        }

        await alerts.Save(alert, cancellationToken);
        return new SaveJobAlertResponse(alert.Id, alert.Criteria.Job, alert.Criteria.Town, alert.Criteria.ContractType, alert.Criteria.MinLevel);
    }
}