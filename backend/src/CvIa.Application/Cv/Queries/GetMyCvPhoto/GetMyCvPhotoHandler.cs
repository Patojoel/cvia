using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Queries.GetMyCvPhoto;

public sealed class GetMyCvPhotoHandler(ICvPhotoReader reader) : IQueryHandler<GetMyCvPhotoQuery, CvPhotoReadModel>
{
    public async Task<CvPhotoReadModel> Handle(GetMyCvPhotoQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.UserId, cancellationToken) ?? throw new CvPhotoNotFound();
}