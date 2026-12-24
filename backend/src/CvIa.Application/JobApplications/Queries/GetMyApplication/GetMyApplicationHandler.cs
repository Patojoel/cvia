using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications.Queries.GetMyApplication;

/// <summary>Absente ou d'un autre compte : 404. L'étape et la relance due se déduisent avec les règles du domaine.</summary>
public sealed class GetMyApplicationHandler(IMyApplicationReader reader, TimeProvider clock) : IQueryHandler<GetMyApplicationQuery, ApplicationReadModel>
{
    public async Task<ApplicationReadModel> Handle(GetMyApplicationQuery query, CancellationToken cancellationToken)
    {
        var row = await reader.Find(query.UserId, query.ApplicationId, cancellationToken) ?? throw new ApplicationNotFound();
        var last = row.Steps.Count > 0 ? row.Steps[^1] : null;
        var stage = ApplicationRules.StageOf(last?.Step);
        var lastSentAt = row.Sends[^1].SentAt;
        var now = clock.GetUtcNow();
        var canFollowUp = stage is ApplicationStages.Sent or ApplicationStages.Interview
            && row.Sends.Count <= ApplicationRules.MaxFollowUps
            && now - lastSentAt >= ApplicationRules.MinBetweenSends;
        return new ApplicationReadModel(
            row.Id, row.OfferId, row.TailoredCvId, row.Title, row.Company, row.Location, row.Deadline, stage,
            stage == ApplicationStages.Interview ? last!.OccursAt : null,
            ApplicationRules.IsFollowUpDue(stage, row.Sends.Count, lastSentAt, now),
            canFollowUp, row.Note, row.Version, row.Sends, row.Steps);
    }
}