using CvIa.Application.Shared;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Queries.GetMyProjectDescription;

public sealed class GetMyProjectDescriptionHandler(IMyProjectDescriptionReader reader)
    : IQueryHandler<GetMyProjectDescriptionQuery, ProjectDescriptionReadModel>
{
    public async Task<ProjectDescriptionReadModel> Handle(GetMyProjectDescriptionQuery query, CancellationToken cancellationToken)
    {
        var row = await reader.Find(query.UserId, query.DescriptionId, cancellationToken) ?? throw new ProjectDescriptionNotFound();
        var status = row.Text is not null ? "ready" : row.Outcome is null ? "writing" : "failed";
        return new ProjectDescriptionReadModel(row.Id, status, status == "failed" ? row.ErrorCode : null, row.Text);
    }
}