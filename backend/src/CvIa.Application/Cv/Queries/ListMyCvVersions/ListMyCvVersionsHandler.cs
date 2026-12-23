using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Queries.ListMyCvVersions;

public sealed class ListMyCvVersionsHandler(IMyCvVersionsReader reader) : IQueryHandler<ListMyCvVersionsQuery, IReadOnlyList<CvVersionSummary>>
{
    public async Task<IReadOnlyList<CvVersionSummary>> Handle(ListMyCvVersionsQuery query, CancellationToken cancellationToken) =>
        await reader.List(query.UserId, query.TailoredCvId, query.Letter, cancellationToken)
            ?? (query.Letter ? throw new CoverLetterNotFound() : throw new TailoredCvNotFound());
}