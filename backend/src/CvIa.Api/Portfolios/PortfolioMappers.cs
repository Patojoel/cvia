using CvIa.Application.Portfolios.Commands.RequestProjectDescription;
using CvIa.Application.Portfolios.Commands.SavePortfolio;
using CvIa.Application.Portfolios.Commands.SavePortfolioProject;
using CvIa.Application.Shared;

namespace CvIa.Api.Portfolios;

internal static class PortfolioMappers
{
    public static SavePortfolioCommand ToCommand(SavePortfolioRequest body, ICurrentUser user) => new(user.UserId, body.Template, body.Intro);

    public static SavePortfolioProjectCommand ToCommand(Guid projectId, SavePortfolioProjectRequest body, ICurrentUser user) =>
        new(user.UserId, projectId, body.Title, body.Role, body.Description, body.Links);

    public static RequestProjectDescriptionCommand ToCommand(RequestProjectDescriptionRequest body, string idempotencyKey, ICurrentUser user) =>
        new(user.UserId, body.Id, body.Title, body.Role, body.Notes, body.Language, idempotencyKey);
}