using CvIa.Api.Billing;
using CvIa.Api.Cv.Mappers;
using CvIa.Api.Cv.Requests;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Cv.Commands.ChooseCvPhoto;
using CvIa.Application.Cv.Commands.DeleteCvPhoto;
using CvIa.Application.Cv.Commands.RequestPhotoRetouch;
using CvIa.Application.Cv.Commands.UploadCvPhoto;
using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.Cv;

/// <summary>UC-040 et UC-046 : la photo du CV, sa retouche et le choix de la photo montrée.</summary>
internal static class CvPhotoEndpoints
{
    public static void MapPhoto(RouteGroupBuilder cv)
    {
        var photo = cv.MapGroup("/photo");

        photo.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyCvPhotoQuery(user.UserId), ct))
            .WithName("GetMyCvPhoto")
            .WithSummary("Lire l'état de la photo du CV : envoyée, retouchée, laquelle est montrée")
            .Produces<CvPhotoReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // UC-040 R1 : multipart, champ « photo » (2 Mo), déjà recadrée par le téléphone ; type lu sur le contenu (JPEG, PNG, WebP).
        photo.MapPut("", async (HttpRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var (content, _) = await Uploads.Photo(request, ct);
                    return await commands.Send(new UploadCvPhotoCommand(user.UserId, content), ct);
                })
            .DisableAntiforgery()
            .RequireRateLimiting(RateLimitPolicies.DocumentsPerUser)
            .WithMetadata(new ImageUploadRoute())
            .WithName("UploadCvPhoto")
            .WithSummary("Envoyer ou remplacer la photo du CV (une retouche existante est retirée)")
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<UploadCvPhotoResponse>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        photo.MapDelete("", (ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(new DeleteCvPhotoCommand(user.UserId), ct))
            .WithName("DeleteCvPhoto")
            .WithSummary("Retirer la photo du CV et sa retouche")
            .Produces<DeleteCvPhotoResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // L'image elle-même : jamais mise en cache partagé, elle appartient au compte.
        photo.MapGet("/{variant:regex(^(current|original|retouched)$)}", async (
                string variant, HttpResponse response, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                {
                    var image = await queries.Send(CvMappers.ToPhotoQuery(variant, user), ct);
                    response.Headers.CacheControl = "private, no-store";
                    return TypedResults.File(image.Content, image.ContentType);
                })
            .WithName("GetMyCvPhotoImage")
            .WithSummary("Lire l'image de la photo : celle montrée (current), l'originale ou la retouchée")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "image/jpeg", "image/png", "image/webp")
            .ProducesProblem(StatusCodes.Status404NotFound);

        photo.MapPut("/choice", (ChooseCvPhotoRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(CvMappers.ToCommand(body, user), ct))
            .WithName("ChooseCvPhoto")
            .WithSummary("Montrer la photo retouchée ou revenir à l'originale (gratuit)")
            .Produces<ChooseCvPhotoResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // UC-046 : 3 crédits réservés au clic, débités à la livraison, rendus en cas d'échec.
        photo.MapPost("/retouches", async Task<Results<Accepted<RequestPhotoRetouchResponse>, ProblemHttpResult>> (
                RequestPhotoRetouchRequest body,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(CvMappers.ToCommand(body, idempotencyKey!, user), ct);
                    return TypedResults.Accepted($"/api/v1/me/ai-jobs/{response.JobId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.AiJobsPerUser)
            .WithName("RequestPhotoRetouch")
            .WithSummary("Retoucher la photo du CV (3 crédits, en-tête Idempotency-Key obligatoire)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}