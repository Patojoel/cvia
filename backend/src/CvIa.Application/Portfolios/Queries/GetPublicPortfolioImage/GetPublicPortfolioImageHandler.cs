using CvIa.Application.Portfolios.Queries.GetMyPortfolioImage;
using CvIa.Application.Portfolios.Queries.GetPublicPortfolio;
using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Queries.GetPublicPortfolioImage;

/// <summary>L'image est lue parmi celles du compte du site : celle d'un autre site est introuvable.</summary>
public sealed class GetPublicPortfolioImageHandler(IPublicSiteReader sites, IQueryDispatcher queries)
    : IQueryHandler<GetPublicPortfolioImageQuery, PublicPortfolioImage>
{
    public async Task<PublicPortfolioImage> Handle(GetPublicPortfolioImageQuery query, CancellationToken cancellationToken)
    {
        var site = await sites.Open(query.Address, queries, cancellationToken);
        var image = await queries.Send(new GetMyPortfolioImageQuery(site.UserId, query.ImageId), cancellationToken);
        return new PublicPortfolioImage(image.Content, site.IsListed);
    }
}