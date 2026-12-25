using CvIa.Api.Billing;
using CvIa.Api.Cv;
using CvIa.Api.Shared;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Portfolios.Commands.AddPortfolioImage;
using CvIa.Application.Portfolios.Commands.DeletePortfolio;
using CvIa.Application.Portfolios.Commands.DeletePortfolioImage;
using CvIa.Application.Portfolios.Commands.DeletePortfolioProject;
using CvIa.Application.Portfolios.Commands.RequestProjectDescription;
using CvIa.Application.Portfolios.Commands.SavePortfolio;
using CvIa.Application.Portfolios.Commands.SavePortfolioProject;
using CvIa.Application.Portfolios.Queries.GetMyPortfolio;
using CvIa.Application.Portfolios.Queries.GetMyPortfolioImage;
using CvIa.Application.Portfolios.Queries.GetMyProjectDescription;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Portfolios.Errors;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.Portfolios;

/// <summary>UC-101 et UC-102 : son portfolio, gratuit ; faire écrire la description d'un projet, pour 1 crédit.</summary>
public static class PortfoliosEndpoints
{
    public static IEndpointRouteBuilder MapPortfolios(this IEndpointRouteBuilder api)
    {
        var portfolio = api.MapGroup("/me/portfolio").WithTags("Portfolios").RequireAuthorization();

        portfolio.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) => queries.Send(new GetMyPortfolioQuery(user.UserId), ct))
            .WithName("GetMyPortfolio")
            .WithSummary("Lire son portfolio ; vide s'il n'a rien enregistré")
            .Produces<PortfolioReadModel>();

        portfolio.MapPut("", (SavePortfolioRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(PortfolioMappers.ToCommand(body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("SavePortfolio")
            .WithSummary("Choisir le modèle et la présentation de son portfolio (gratuit)")
            .Produces<SavePortfolioResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        portfolio.MapDelete("", async Task<NoContent> (ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new DeletePortfolioCommand(user.UserId), ct);
                    return TypedResults.NoContent();
                })
            .WithName("DeletePortfolio")
            .WithSummary("Effacer son portfolio, ses projets et leurs images")
            .ProducesProblem(StatusCodes.Status404NotFound);

        MapProjects(portfolio);
        MapDescriptions(portfolio);
        return api;
    }

    private static void MapProjects(RouteGroupBuilder portfolio)
    {
        portfolio.MapPut("/projects/{projectId:guid}", (
                Guid projectId, SavePortfolioProjectRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(PortfolioMappers.ToCommand(projectId, body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("SavePortfolioProject")
            .WithSummary("Ajouter un projet au portfolio ou le modifier (12 au plus)")
            .Produces<SavePortfolioProjectResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        portfolio.MapDelete("/projects/{projectId:guid}", async Task<NoContent> (
                Guid projectId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new DeletePortfolioProjectCommand(user.UserId, projectId), ct);
                    return TypedResults.NoContent();
                })
            .WithName("DeletePortfolioProject")
            .WithSummary("Retirer un projet et ses images")
            .ProducesProblem(StatusCodes.Status404NotFound);

        // UC-101 R5 : multipart, champ « image » (2 Mo), déjà réduite par le téléphone ; refaite en WebP par le serveur.
        portfolio.MapPut("/projects/{projectId:guid}/images/{imageId:guid}", async (
                Guid projectId, Guid imageId, HttpRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var (content, _) = await Uploads.Read(request, "image", CvFiles.MaxPhotoBytes, () => new PortfolioImageInvalid(), ct);
                    return await commands.Send(new AddPortfolioImageCommand(user.UserId, projectId, imageId, content), ct);
                })
            .DisableAntiforgery()
            .RequireRateLimiting(RateLimitPolicies.DocumentsPerUser)
            .WithName("AddPortfolioImage")
            .WithSummary("Ajouter une image à un projet (5 au plus)")
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<AddPortfolioImageResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        portfolio.MapDelete("/projects/{projectId:guid}/images/{imageId:guid}", async Task<NoContent> (
                Guid projectId, Guid imageId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new DeletePortfolioImageCommand(user.UserId, projectId, imageId), ct);
                    return TypedResults.NoContent();
                })
            .WithName("DeletePortfolioImage")
            .WithSummary("Retirer une image d'un projet")
            .ProducesProblem(StatusCodes.Status404NotFound);

        portfolio.MapGet("/images/{imageId:guid}", async (Guid imageId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                TypedResults.File((await queries.Send(new GetMyPortfolioImageQuery(user.UserId, imageId), ct)).Content, "image/webp"))
            .WithMetadata(BrowserCacheable.Instance)
            .WithName("GetMyPortfolioImage")
            .WithSummary("Lire une image de son portfolio")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "image/webp")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapDescriptions(RouteGroupBuilder portfolio)
    {
        // UC-102 : 1 crédit réservé au clic, rendu en cas d'échec ; le texte est proposé, jamais enregistré dans le portfolio.
        portfolio.MapPost("/descriptions", async Task<Results<Accepted<RequestProjectDescriptionResponse>, ProblemHttpResult>> (
                RequestProjectDescriptionRequest body,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(PortfolioMappers.ToCommand(body, idempotencyKey!, user), ct);
                    return TypedResults.Accepted($"/api/v1/me/portfolio/descriptions/{response.DescriptionId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.AiJobsPerUser)
            .WithName("RequestProjectDescription")
            .WithSummary("Faire écrire la description d'un projet (1 crédit, en-tête Idempotency-Key obligatoire)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        portfolio.MapGet("/descriptions/{descriptionId:guid}", (Guid descriptionId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyProjectDescriptionQuery(user.UserId, descriptionId), ct))
            .WithName("GetMyProjectDescription")
            .WithSummary("Lire la description proposée : writing, ready ou failed")
            .Produces<ProjectDescriptionReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}