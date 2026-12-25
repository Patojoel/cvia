using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Queries.GetMyWrittenMessage;

public sealed record GetMyWrittenMessageQuery(Guid UserId, Guid MessageId) : IQuery<WrittenMessageReadModel>;