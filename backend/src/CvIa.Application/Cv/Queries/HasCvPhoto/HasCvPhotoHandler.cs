using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.HasCvPhoto;

public sealed class HasCvPhotoHandler(ICvPhotoReader reader) : IQueryHandler<HasCvPhotoQuery, bool>
{
    public async Task<bool> Handle(HasCvPhotoQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.UserId, cancellationToken) is not null;
}