using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Cv.Queries.HasGlobalCv;
using CvIa.Application.Portfolios.Queries.CheckSiteAddress;
using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Queries.GetMyPortfolio;

/// <summary>Sans rien d'enregistré : les valeurs de départ.</summary>
public sealed class GetMyPortfolioHandler(IMyPortfolioReader reader, ISiteAddressReader addresses, IQueryDispatcher queries)
    : IQueryHandler<GetMyPortfolioQuery, PortfolioReadModel>
{
    public async Task<PortfolioReadModel> Handle(GetMyPortfolioQuery query, CancellationToken cancellationToken)
    {
        var row = await reader.Find(query.UserId, cancellationToken)
            ?? new MyPortfolioRow(PortfolioTemplates.Mosaique, "", "", null, [], null);
        var style = row.Style ?? PortfolioStyle.StartOf(row.Template);
        return new PortfolioReadModel(
            row.Template, style.Palette, style.HiddenSections, row.Headline, row.Intro, row.Projects, row.Site,
            await Suggestion(query.UserId, cancellationToken), IsSaved: row.Style is not null);
    }

    private async Task<string> Suggestion(Guid userId, CancellationToken cancellationToken)
    {
        if (!await queries.Send(new HasGlobalCvQuery(userId), cancellationToken))
        {
            return "";
        }

        var cv = await queries.Send(new GetMyGlobalCvQuery(userId), cancellationToken);
        return await addresses.FirstFree(userId, SiteAddress.Propose(cv.Document.Identity.FullName), cancellationToken);
    }
}