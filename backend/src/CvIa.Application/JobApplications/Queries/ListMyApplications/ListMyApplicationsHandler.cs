using CvIa.Application.Shared;
using CvIa.Domain.JobApplications;

namespace CvIa.Application.JobApplications.Queries.ListMyApplications;

public sealed class ListMyApplicationsHandler(IMyApplicationsReader reader, TimeProvider clock)
    : IQueryHandler<ListMyApplicationsQuery, ApplicationsReadModel>
{
    public async Task<ApplicationsReadModel> Handle(ListMyApplicationsQuery query, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var month = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var toSend = await reader.ToSend(query.UserId, cancellationToken);
        var sent = await reader.Sent(query.UserId, cancellationToken);
        return new ApplicationsReadModel(
            await reader.CountSince(query.UserId, month, cancellationToken), toSend, sent.Select(row => Summary(row, now)).ToList());
    }

    private static ApplicationSummary Summary(ApplicationSummaryRow row, DateTimeOffset now)
    {
        var stage = ApplicationRules.StageOf(row.LastStep);
        return new ApplicationSummary(
            row.Id, row.OfferId, row.Title, row.Company, stage, stage == ApplicationStages.Interview ? row.OccursAt : null, row.Channel, row.Sends,
            row.LastSentAt, ApplicationRules.IsFollowUpDue(stage, row.Sends, row.LastSentAt, now));
    }
}