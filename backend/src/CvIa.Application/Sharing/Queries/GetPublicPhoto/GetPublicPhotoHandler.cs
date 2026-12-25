using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Cv.Queries.GetMyCvPhotoImage;
using CvIa.Application.Shared;
using CvIa.Application.Sharing.Queries.GetPublicPage;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Sharing.Queries.GetPublicPhoto;

/// <summary>La photo suit exactement la page : pas de page (portfolio vide, CV supprimé), ou une page sans photo, pas de photo.</summary>
public sealed class GetPublicPhotoHandler(IPublicPageReader pages, IQueryDispatcher queries) : IQueryHandler<GetPublicPhotoQuery, CvPhotoImage>
{
    public async Task<CvPhotoImage> Handle(GetPublicPhotoQuery query, CancellationToken cancellationToken)
    {
        var shown = await queries.Send(new GetPublicPageQuery(query.Token), cancellationToken);
        var page = await pages.Open(query.Token, queries, cancellationToken);
        return shown.HasPhoto
            ? await queries.Send(new GetMyCvPhotoImageQuery(page.UserId, CvPhotoVariant.Current), cancellationToken)
            : throw new CvPhotoNotFound();
    }
}