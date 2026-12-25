using CvIa.Application.Shared;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Queries.GetMyPortfolioImage;

public sealed class GetMyPortfolioImageHandler(IMyPortfolioImageReader reader) : IQueryHandler<GetMyPortfolioImageQuery, PortfolioImageReadModel>
{
    public async Task<PortfolioImageReadModel> Handle(GetMyPortfolioImageQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.UserId, query.ImageId, cancellationToken) ?? throw new PortfolioImageNotFound();
}