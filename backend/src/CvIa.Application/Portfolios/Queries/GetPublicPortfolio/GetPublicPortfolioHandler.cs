using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Cv.Queries.HasCvPhoto;
using CvIa.Application.Portfolios.Queries.GetMyPortfolio;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Application.Portfolios.Queries.GetPublicPortfolio;

/// <summary>Le site du moment : les projets du portfolio et le CV global tel qu'il est à la visite (UC-109 R4).</summary>
public sealed class GetPublicPortfolioHandler(IPublicSiteReader sites, IMyPortfolioReader portfolios, IQueryDispatcher queries)
    : IQueryHandler<GetPublicPortfolioQuery, PublicPortfolioReadModel>
{
    public async Task<PublicPortfolioReadModel> Handle(GetPublicPortfolioQuery query, CancellationToken cancellationToken)
    {
        var site = await sites.Open(query.Address, queries, cancellationToken);
        var portfolio = await portfolios.Find(site.UserId, cancellationToken) ?? throw new PortfolioSiteNotFound();
        var cv = (await queries.Send(new GetMyGlobalCvQuery(site.UserId), cancellationToken)).Document;
        var style = portfolio.Style ?? PortfolioStyle.StartOf(portfolio.Template);
        var shown = SiteContent.Of(cv, new SiteChoices(style.HiddenSections, portfolio.Headline, portfolio.Intro, site.ShowsPhone));
        var hasPhoto = await PublicSites.ShowsPhoto(queries, site.UserId, cancellationToken)
            && await queries.Send(new HasCvPhotoQuery(site.UserId), cancellationToken);
        return new PublicPortfolioReadModel(
            CvLanguages.Of(cv, "fr"), hasPhoto, site.IsListed, portfolio.Template, style.Palette, shown.Identity, shown.Headline,
            shown.Intro, shown.Skills, shown.Experiences, shown.Educations, shown.Links, portfolio.Projects);
    }
}