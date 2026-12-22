using CvIa.Application.Shared;

namespace CvIa.Application.Ai.Queries.GetMyAiJob;

public sealed record GetMyAiJobQuery(Guid UserId, Guid JobId) : IQuery<AiJobReadModel>;