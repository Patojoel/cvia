using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Queries.GetMyPortfolio;

public sealed class GetMyPortfolioHandler(IMyPortfolioReader reader) : IQueryHandler<GetMyPortfolioQuery, PortfolioReadModel>
{
    public async Task<PortfolioReadModel> Handle(GetMyPortfolioQuery query, CancellationToken cancellationToken) =>
        await reader.Find(query.UserId, cancellationToken) ?? new PortfolioReadModel(PortfolioTemplates.General, "", [], IsSaved: false);
}