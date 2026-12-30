using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Cv.Queries.GetMyCvPhotoImage;
using CvIa.Application.Portfolios.Queries.GetPublicPortfolio;
using CvIa.Application.Shared;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Queries.GetPublicPortfolioPhoto;

/// <summary>
/// La photo suit la page : pas de site, ou une photo que le candidat ne montre pas, pas de photo. Sans relire toute la page : cette route
/// est appelée sans compte et souvent.
/// </summary>
public sealed class GetPublicPortfolioPhotoHandler(IPublicSiteReader sites, IQueryDispatcher queries)
    : IQueryHandler<GetPublicPortfolioPhotoQuery, PublicPortfolioPhoto>
{
    public async Task<PublicPortfolioPhoto> Handle(GetPublicPortfolioPhotoQuery query, CancellationToken cancellationToken)
    {
        var site = await sites.Open(query.Address, queries, cancellationToken);
        return await PublicSites.ShowsPhoto(queries, site.UserId, cancellationToken)
            ? new PublicPortfolioPhoto(
                await queries.Send(new GetMyCvPhotoImageQuery(site.UserId, CvPhotoVariant.Current), cancellationToken), site.IsListed)
            : throw new PortfolioSiteNotFound();
    }
}