using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.ListMyTailoredCvs;

public sealed class ListMyTailoredCvsHandler(IMyTailoredCvsReader reader) : IQueryHandler<ListMyTailoredCvsQuery, IReadOnlyList<TailoredCvSummary>>
{
    public Task<IReadOnlyList<TailoredCvSummary>> Handle(ListMyTailoredCvsQuery query, CancellationToken cancellationToken) =>
        reader.List(query.UserId, cancellationToken);
}