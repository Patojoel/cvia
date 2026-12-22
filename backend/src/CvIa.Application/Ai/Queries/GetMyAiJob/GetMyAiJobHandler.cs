using CvIa.Application.Shared;
using CvIa.Domain.Ai.Errors;

namespace CvIa.Application.Ai.Queries.GetMyAiJob;

/// <summary>Sans fin écrite, la tâche est en cours ; absente ou d'un autre compte : 404.</summary>
public sealed class GetMyAiJobHandler(IMyAiJobReader reader) : IQueryHandler<GetMyAiJobQuery, AiJobReadModel>
{
    public async Task<AiJobReadModel> Handle(GetMyAiJobQuery query, CancellationToken cancellationToken)
    {
        var row = await reader.Find(query.UserId, query.JobId, cancellationToken) ?? throw new AiJobNotFound();
        return new AiJobReadModel(row.Id, row.Kind, row.Outcome ?? "pending", row.Outcome == "failed" ? row.ErrorCode : null);
    }
}