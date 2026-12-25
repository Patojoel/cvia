using CvIa.Api.Shared;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Shared;
using CvIa.Application.Sharing.Commands.ClosePublicLink;
using CvIa.Application.Sharing.Commands.SavePublicLink;
using CvIa.Application.Sharing.Queries.GetPublicFile;
using CvIa.Application.Sharing.Queries.GetPublicImage;
using CvIa.Application.Sharing.Queries.GetPublicPage;
using CvIa.Application.Sharing.Queries.GetPublicPhoto;
using CvIa.Application.Sharing.Queries.ListMyPublicLinks;
using CvIa.Domain.Shared.Errors;
using CvIa.Domain.Sharing.Errors;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.Sharing;

/// <summary>UC-100 : ouvrir et fermer la page publique d'un CV ou du portfolio, et la lire sans compte.</summary>
public static class SharingEndpoints
{
    public static IEndpointRouteBuilder MapSharing(this IEndpointRouteBuilder api)
    {
        var mine = api.MapGroup("/me/public-links").WithTags("Sharing").RequireAuthorization();

        mine.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) => queries.Send(new ListMyPublicLinksQuery(user.UserId), ct))
            .WithName("ListMyPublicLinks")
            .WithSummary("Lire ses liens publics ouverts")
            .Produces<IReadOnlyList<PublicLinkReadModel>>();

        mine.MapPut("/{linkId:guid}", (Guid linkId, SavePublicLinkRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(SharingMappers.ToCommand(linkId, body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("SavePublicLink")
            .WithSummary("Ouvrir le lien public d'un CV ou du portfolio, ou changer ce qu'il montre (gratuit)")
            .Produces<SavePublicLinkResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        mine.MapDelete("/{linkId:guid}", async Task<NoContent> (Guid linkId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new ClosePublicLinkCommand(user.UserId, linkId), ct);
                    return TypedResults.NoContent();
                })
            .WithName("ClosePublicLink")
            .WithSummary("Fermer un lien public : la page ne répond plus, l'adresse ne servira plus")
            .ProducesProblem(StatusCodes.Status404NotFound);

        MapPublicPages(api);
        return api;
    }

    /// <summary>
    /// Sans compte : le jeton de 128 bits donne l'accès. Un jeton inconnu, un lien fermé et un compte fermé répondent la même erreur 404.
    /// Aucune de ces pages ne doit entrer dans un moteur de recherche.
    /// </summary>
    private static void MapPublicPages(IEndpointRouteBuilder api)
    {
        var pages = api.MapGroup("/public/{token:length(22)}").WithTags("PublicPages").AllowAnonymous()
            .AddEndpointFilter(async (context, next) =>
            {
                context.HttpContext.Response.Headers["X-Robots-Tag"] = "noindex, nofollow, noarchive";
                try
                {
                    return await next(context);
                }
                catch (NotFoundError missing) when (missing is not PublicLinkNotFound)
                {
                    // « CV introuvable » ou « image introuvable » dirait à un visiteur ce qui existe derrière l'adresse.
                    throw new PublicLinkNotFound();
                }
            });

        pages.MapGet("", (string token, IQueryDispatcher queries, CancellationToken ct) => queries.Send(new GetPublicPageQuery(token), ct))
            .RequireRateLimiting(RateLimitPolicies.PublicPagesPerIp)
            .WithName("GetPublicPage")
            .WithSummary("Lire la page publique d'un CV ou d'un portfolio, sans les informations privées")
            .Produces<PublicPageReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        pages.MapGet("/photo", async (string token, IQueryDispatcher queries, CancellationToken ct) =>
                {
                    var photo = await queries.Send(new GetPublicPhotoQuery(token), ct);
                    return TypedResults.File(photo.Content, photo.ContentType);
                })
            .RequireRateLimiting(RateLimitPolicies.PublicImagesPerIp)
            .WithName("GetPublicPhoto")
            .WithSummary("Lire la photo de la page publique")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "image/jpeg", "image/png", "image/webp")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        pages.MapGet("/images/{imageId:guid}", async (string token, Guid imageId, IQueryDispatcher queries, CancellationToken ct) =>
                TypedResults.File((await queries.Send(new GetPublicImageQuery(token, imageId), ct)).Content, "image/webp"))
            .RequireRateLimiting(RateLimitPolicies.PublicImagesPerIp)
            .WithMetadata(BrowserCacheable.Instance)
            .WithName("GetPublicImage")
            .WithSummary("Lire une image d'un projet du portfolio public")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "image/webp")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        pages.MapGet("/document.pdf", async (string token, IQueryDispatcher queries, CancellationToken ct) =>
                {
                    var file = await queries.Send(new GetPublicFileQuery(token), ct);
                    return TypedResults.File(file.Content, file.ContentType, file.FileName);
                })
            .RequireRateLimiting(RateLimitPolicies.PublicFilesPerIp)
            .WithName("DownloadPublicCv")
            .WithSummary("Télécharger le PDF du CV de la page publique")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "application/pdf")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}