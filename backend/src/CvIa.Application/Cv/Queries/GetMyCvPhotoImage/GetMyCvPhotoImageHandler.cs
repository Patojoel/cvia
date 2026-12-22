using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Queries.GetMyCvPhotoImage;

/// <summary>L'image demandée ; pas de photo, ou pas de retouche demandée : 404.</summary>
public sealed class GetMyCvPhotoImageHandler(ICvPhotoReader reader) : IQueryHandler<GetMyCvPhotoImageQuery, CvPhotoImage>
{
    public async Task<CvPhotoImage> Handle(GetMyCvPhotoImageQuery query, CancellationToken cancellationToken) =>
        await reader.Image(query.UserId, query.Variant, cancellationToken) ?? throw new CvPhotoNotFound();
}