using CvIa.Application.Portfolios.Commands.PublishSite;
using CvIa.Application.Portfolios.Commands.RequestProjectDescription;
using CvIa.Application.Portfolios.Commands.SavePortfolio;
using CvIa.Application.Portfolios.Commands.SavePortfolioProject;
using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;

namespace CvIa.Api.Portfolios;

internal static class PortfolioMappers
{
    public static SavePortfolioCommand ToCommand(SavePortfolioRequest body, ICurrentUser user) =>
        new(user.UserId, new PortfolioAppearance(body.Template, body.Palette, body.HiddenSections, body.Headline, body.Intro));

    public static PublishSiteCommand ToCommand(PublishSiteRequest body, ICurrentUser user) =>
        new(user.UserId, new SitePublication(body.Address, body.ShowsPhone, body.IsListed));

    public static SavePortfolioProjectCommand ToCommand(Guid projectId, SavePortfolioProjectRequest body, ICurrentUser user) =>
        new(user.UserId, projectId, body.Title, body.Role, body.Year, body.Place, body.Description, body.Links);

    public static RequestProjectDescriptionCommand ToCommand(RequestProjectDescriptionRequest body, string idempotencyKey, ICurrentUser user) =>
        new(user.UserId, body.Id, body.Title, body.Role, body.Notes, body.Language, idempotencyKey);
}