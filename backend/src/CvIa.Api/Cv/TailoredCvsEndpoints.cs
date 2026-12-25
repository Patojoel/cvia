using CvIa.Api.Billing;
using CvIa.Api.Cv.Mappers;
using CvIa.Api.Cv.Requests;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Cv.Commands.DeleteTailoredCv;
using CvIa.Application.Cv.Commands.DuplicateTailoredCv;
using CvIa.Application.Cv.Commands.RenameTailoredCv;
using CvIa.Application.Cv.Commands.RequestCvTranslation;
using CvIa.Application.Cv.Commands.RequestTailoredCv;
using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.Cv.Queries.ListMyTailoredCvs;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.Cv;

public static class TailoredCvsEndpoints
{
    public static IEndpointRouteBuilder MapTailoredCvs(this IEndpointRouteBuilder api)
    {
        var cvs = api.MapGroup("/me/tailored-cvs").WithTags("TailoredCvs").RequireAuthorization();

        // UC-060 : 3 crédits réservés au clic, débités quand le CV est prêt, rendus en cas d'échec (R1).
        cvs.MapPost("", async Task<Results<Accepted<RequestTailoredCvResponse>, ProblemHttpResult>> (
                RequestTailoredCvRequest body,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(TailoredCvMappers.ToCommand(body, idempotencyKey!, user), ct);
                    return TypedResults.Accepted($"/api/v1/me/tailored-cvs/{response.TailoredCvId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.AiJobsPerUser)
            .WithName("RequestTailoredCv")
            .WithSummary("Générer un CV adapté à une offre (3 crédits, 4 avec la lettre ; en-tête Idempotency-Key obligatoire)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-097 : 2 crédits réservés au clic, rendus en cas d'échec ; la traduction se suit et se modifie comme un CV adapté.
        api.MapPost("/me/cv-translations", async Task<Results<Accepted<RequestCvTranslationResponse>, ProblemHttpResult>> (
                RequestCvTranslationRequest body,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(TailoredCvMappers.ToCommand(body, idempotencyKey!, user), ct);
                    return TypedResults.Accepted($"/api/v1/me/tailored-cvs/{response.TailoredCvId}", response);
                })
            .WithTags("TailoredCvs")
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.AiJobsPerUser)
            .WithName("RequestCvTranslation")
            .WithSummary("Traduire son CV global ou un CV adapté dans l'autre langue (2 crédits ; en-tête Idempotency-Key obligatoire)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-061 R1.
        cvs.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new ListMyTailoredCvsQuery(user.UserId), ct))
            .WithName("ListMyTailoredCvs")
            .WithSummary("Lister ses CV adaptés, les plus récents en haut")
            .Produces<IReadOnlyList<TailoredCvSummary>>();

        cvs.MapGet("/{tailoredCvId:guid}", (Guid tailoredCvId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyTailoredCvQuery(user.UserId, tailoredCvId), ct))
            .WithName("GetMyTailoredCv")
            .WithSummary("Lire un CV adapté : en génération, prêt (document, score avant et après, écarts) ou en échec")
            .Produces<TailoredCvReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        cvs.MapPut("/{tailoredCvId:guid}/title", (
                Guid tailoredCvId, RenameTailoredCvRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(TailoredCvMappers.ToCommand(tailoredCvId, body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("RenameTailoredCv")
            .WithSummary("Renommer un CV adapté (gratuit)")
            .Produces<RenameTailoredCvResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        cvs.MapPost("/{tailoredCvId:guid}/copies", async Task<Created<DuplicateTailoredCvResponse>> (
                Guid tailoredCvId, DuplicateTailoredCvRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var response = await commands.Send(TailoredCvMappers.ToCommand(tailoredCvId, body, user), ct);
                    return TypedResults.Created($"/api/v1/me/tailored-cvs/{response.TailoredCvId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("DuplicateTailoredCv")
            .WithSummary("Dupliquer un CV adapté prêt (gratuit, copie indépendante)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        cvs.MapDelete("/{tailoredCvId:guid}", async Task<NoContent> (
                Guid tailoredCvId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new DeleteTailoredCvCommand(user.UserId, tailoredCvId), ct);
                    return TypedResults.NoContent();
                })
            .WithName("DeleteTailoredCv")
            .WithSummary("Supprimer un CV adapté (définitif, sans remboursement)")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        cvs.MapTailoredCvEdits();
        return api;
    }
}