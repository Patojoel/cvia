using CvIa.Api.Billing;
using CvIa.Api.Cv;
using CvIa.Api.Shared;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Portfolios.Commands.AddPortfolioImage;
using CvIa.Application.Portfolios.Commands.DeletePortfolio;
using CvIa.Application.Portfolios.Commands.DeletePortfolioImage;
using CvIa.Application.Portfolios.Commands.DeletePortfolioProject;
using CvIa.Application.Portfolios.Commands.PublishSite;
using CvIa.Application.Portfolios.Commands.RequestProjectDescription;
using CvIa.Application.Portfolios.Commands.SavePortfolio;
using CvIa.Application.Portfolios.Commands.SavePortfolioProject;
using CvIa.Application.Portfolios.Commands.UnpublishSite;
using CvIa.Application.Portfolios.Queries.CheckSiteAddress;
using CvIa.Application.Portfolios.Queries.GetMyPortfolio;
using CvIa.Application.Portfolios.Queries.GetMyPortfolioImage;
using CvIa.Application.Portfolios.Queries.GetMyProjectDescription;
using CvIa.Application.Portfolios.Queries.GetPublicPortfolio;
using CvIa.Application.Portfolios.Queries.GetPublicPortfolioImage;
using CvIa.Application.Portfolios.Queries.GetPublicPortfolioPhoto;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Portfolios.Errors;
using CvIa.Domain.Shared.Errors;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.Portfolios;

/// <summary>
/// UC-101, UC-109, UC-110 : son portfolio et son site, gratuits, lisibles sans compte à son adresse ; UC-102 : faire écrire la description
/// d'un projet, pour 1 crédit.
/// </summary>
public static class PortfoliosEndpoints
{
    private const string Indexable = "site-indexable";

    public static IEndpointRouteBuilder MapPortfolios(this IEndpointRouteBuilder api)
    {
        MapPublicSites(api);

        var portfolio = api.MapGroup("/me/portfolio").WithTags("Portfolios").RequireAuthorization();

        portfolio.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) => queries.Send(new GetMyPortfolioQuery(user.UserId), ct))
            .WithName("GetMyPortfolio")
            .WithSummary("Lire son portfolio et son site ; les valeurs de départ s'il n'a rien enregistré")
            .Produces<PortfolioReadModel>();

        portfolio.MapPut("", (SavePortfolioRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(PortfolioMappers.ToCommand(body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("SavePortfolio")
            .WithSummary("Choisir l'allure et la présentation de son portfolio (gratuit)")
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
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("DeletePortfolio")
            .WithSummary("Effacer son portfolio, ses projets et leurs images")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        MapSite(portfolio);
        MapProjects(portfolio);
        MapDescriptions(portfolio);
        return api;
    }

    private static void MapSite(RouteGroupBuilder portfolio)
    {
        portfolio.MapPut("/site", (PublishSiteRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(PortfolioMappers.ToCommand(body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("PublishSite")
            .WithSummary("Mettre son site en ligne ou changer son adresse et ses réglages (gratuit)")
            .Produces<PublishSiteResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        portfolio.MapDelete("/site", async Task<NoContent> (ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new UnpublishSiteCommand(user.UserId), ct);
                    return TypedResults.NoContent();
                })
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("UnpublishSite")
            .WithSummary("Retirer son site du web ; l'adresse reste au compte")
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        portfolio.MapGet("/addresses/{address}", (string address, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new CheckSiteAddressQuery(user.UserId, address), ct))
            .RequireRateLimiting(RateLimitPolicies.SiteAddressesPerUser)
            .WithName("CheckSiteAddress")
            .WithSummary("Savoir si une adresse de site est libre, et en proposer une sinon")
            .Produces<SiteAddressReadModel>()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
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
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("DeletePortfolioProject")
            .WithSummary("Retirer un projet et ses images")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-101 R5 : multipart, champ « image » (2 Mo), déjà réduite par le téléphone ; refaite en WebP par le serveur.
        portfolio.MapPut("/projects/{projectId:guid}/images/{imageId:guid}", async (
                Guid projectId, Guid imageId, HttpRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var (content, _) = await Uploads.Read(request, "image", CvFiles.MaxPhotoBytes, () => new PortfolioImageInvalid(), ct);
                    return await commands.Send(new AddPortfolioImageCommand(user.UserId, projectId, imageId, content), ct);
                })
            .DisableAntiforgery()
            .RequireRateLimiting(RateLimitPolicies.DocumentsPerUser)
            .WithMetadata(new ImageUploadRoute())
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
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("DeletePortfolioImage")
            .WithSummary("Retirer une image d'un projet")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        portfolio.MapGet("/images/{imageId:guid}", async (Guid imageId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                TypedResults.File((await queries.Send(new GetMyPortfolioImageQuery(user.UserId, imageId), ct)).Content, "image/webp"))
            .RequireRateLimiting(RateLimitPolicies.MyImagesPerUser)
            .WithMetadata(BrowserCacheable.Instance)
            .WithName("GetMyPortfolioImage")
            .WithSummary("Lire une image de son portfolio")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "image/webp")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }

    /// <summary>
    /// Sans compte, à l'adresse choisie. Adresse inconnue, site retiré et compte fermé répondent la même erreur 404. Tant que le candidat ne
    /// l'a pas permis, rien n'entre dans un moteur de recherche.
    /// </summary>
    private static void MapPublicSites(IEndpointRouteBuilder api)
    {
        var sites = api.MapGroup("/public/portfolios/{address}").WithTags("PublicPortfolios").AllowAnonymous()
            .AddEndpointFilter(async (context, next) =>
            {
                // Au départ de la réponse : le gestionnaire d'exceptions vide les en-têtes avant d'écrire un 404.
                context.HttpContext.Response.OnStarting(static state =>
                {
                    var http = (HttpContext)state;
                    if (!http.Items.ContainsKey(Indexable))
                    {
                        http.Response.Headers["X-Robots-Tag"] = "noindex, nofollow, noarchive";
                    }

                    return Task.CompletedTask;
                }, context.HttpContext);
                try
                {
                    return await next(context);
                }
                catch (NotFoundError missing) when (missing is not PortfolioSiteNotFound)
                {
                    // « Image introuvable » ou « CV introuvable » dirait à un visiteur ce qui existe derrière l'adresse.
                    throw new PortfolioSiteNotFound();
                }
            });

        sites.MapGet("", async (string address, HttpResponse response, IQueryDispatcher queries, CancellationToken ct) =>
                {
                    var site = await queries.Send(new GetPublicPortfolioQuery(address), ct);
                    AllowIndexing(response, site.IsListed);
                    return site;
                })
            .RequireRateLimiting(RateLimitPolicies.PublicPagesPerIp)
            .WithName("GetPublicPortfolio")
            .WithSummary("Lire le site d'un candidat, sans les informations privées ni les rubriques cachées")
            .Produces<PublicPortfolioReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        sites.MapGet("/photo", async (string address, HttpResponse response, IQueryDispatcher queries, CancellationToken ct) =>
                {
                    var photo = await queries.Send(new GetPublicPortfolioPhotoQuery(address), ct);
                    AllowIndexing(response, photo.IsListed);
                    return TypedResults.File(photo.Image.Content, photo.Image.ContentType);
                })
            .RequireRateLimiting(RateLimitPolicies.PublicImagesPerIp)
            .WithName("GetPublicPortfolioPhoto")
            .WithSummary("Lire la photo du site")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "image/jpeg", "image/png", "image/webp")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        sites.MapGet("/images/{imageId:guid}", async (
                string address, Guid imageId, HttpResponse response, IQueryDispatcher queries, CancellationToken ct) =>
                {
                    var image = await queries.Send(new GetPublicPortfolioImageQuery(address, imageId), ct);
                    AllowIndexing(response, image.IsListed);
                    return TypedResults.File(image.Content, "image/webp");
                })
            .RequireRateLimiting(RateLimitPolicies.PublicImagesPerIp)
            .WithMetadata(BrowserCacheable.Instance)
            .WithName("GetPublicPortfolioImage")
            .WithSummary("Lire une image d'un projet du site")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "image/webp")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }

    private static void AllowIndexing(HttpResponse response, bool isListed)
    {
        if (isListed)
        {
            response.HttpContext.Items[Indexable] = true;
        }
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