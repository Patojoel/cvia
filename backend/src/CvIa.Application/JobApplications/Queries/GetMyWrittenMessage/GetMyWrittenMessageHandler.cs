using CvIa.Application.Shared;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.Application.JobApplications.Queries.GetMyWrittenMessage;

public sealed class GetMyWrittenMessageHandler(IMyWrittenMessagesReader reader) : IQueryHandler<GetMyWrittenMessageQuery, WrittenMessageReadModel>
{
    public async Task<WrittenMessageReadModel> Handle(GetMyWrittenMessageQuery query, CancellationToken cancellationToken)
    {
        var row = await reader.Find(query.UserId, query.MessageId, cancellationToken) ?? throw new WrittenMessageNotFound();
        var status = row.Body is not null ? "ready" : row.Outcome is null ? "writing" : "failed";
        return new WrittenMessageReadModel(row.Id, row.OfferId, row.Channel, status, status == "failed" ? row.ErrorCode : null, row.Subject, row.Body);
    }
}