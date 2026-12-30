using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.HasGlobalCv;

public sealed class HasGlobalCvHandler(IMyGlobalCvReader reader) : IQueryHandler<HasGlobalCvQuery, bool>
{
    public async Task<bool> Handle(HasGlobalCvQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.UserId, cancellationToken) is not null;
}