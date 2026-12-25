using CvIa.Application.Portfolios.Queries.GetMyPortfolioImage;
using CvIa.Application.Shared;
using CvIa.Domain.Sharing;
using CvIa.Domain.Sharing.Errors;

namespace CvIa.Application.Sharing.Queries.GetPublicImage;

public sealed class GetPublicImageHandler(IPublicPageReader pages, IQueryDispatcher queries) : IQueryHandler<GetPublicImageQuery, PortfolioImageReadModel>
{
    public async Task<PortfolioImageReadModel> Handle(GetPublicImageQuery query, CancellationToken cancellationToken)
    {
        var page = await pages.Open(query.Token, queries, cancellationToken);
        return page.Kind == PublicPageKinds.Portfolio
            ? await queries.Send(new GetMyPortfolioImageQuery(page.UserId, query.ImageId), cancellationToken)
            : throw new PublicLinkNotFound();
    }
}