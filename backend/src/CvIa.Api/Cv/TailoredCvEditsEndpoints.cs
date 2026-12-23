using CvIa.Api.Billing;
using CvIa.Api.Cv.Mappers;
using CvIa.Api.Cv.Requests;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Cv.Commands.EditCoverLetter;
using CvIa.Application.Cv.Commands.EditTailoredCv;
using CvIa.Application.Cv.Commands.RequestCoverLetter;
using CvIa.Application.Cv.Commands.RequestTailoredCvFromDraft;
using CvIa.Application.Cv.Commands.RestoreCoverLetterVersion;
using CvIa.Application.Cv.Commands.RestoreTailoredCvVersion;
using CvIa.Application.Cv.Commands.UpdateTailoredCvs;
using CvIa.Application.Cv.Queries.GetMyCoverLetter;
using CvIa.Application.Cv.Queries.ListMyCvVersions;
using CvIa.Application.Cv.Queries.ListMyTailoredCvs;
using CvIa.Application.Cv.Queries.ListMyTailoredCvUpdates;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.Cv;

/// <summary>UC-062 à UC-067 : CV adapté sans CV global, modification, versions, mise à jour depuis le CV global, lettre.</summary>
internal static class TailoredCvEditsEndpoints
{
    public static void MapTailoredCvEdits(this RouteGroupBuilder cvs)
    {
        // UC-063 : le CV global est créé depuis le brouillon, puis le CV adapté ; 4 crédits, rendus si l'adaptation échoue.
        cvs.MapPost("/from-draft", async Task<Results<Accepted<RequestTailoredCvFromDraftResponse>, ProblemHttpResult>> (
                RequestTailoredCvFromDraftRequest body,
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
            .WithName("RequestTailoredCvFromDraft")
            .WithSummary("Créer son CV global depuis les questions ciblées, puis le CV adapté à l'offre (4 crédits, Idempotency-Key)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-064 R1 : enregistrement par le bouton, gratuit ; une version est créée (UC-065).
        cvs.MapPut("/{tailoredCvId:guid}/document", (
                Guid tailoredCvId, EditTailoredCvRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(TailoredCvMappers.ToCommand(tailoredCvId, body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("EditTailoredCv")
            .WithSummary("Enregistrer un CV adapté modifié (gratuit) ; le score est recalculé")
            .Produces<EditTailoredCvResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-065.
        cvs.MapGet("/{tailoredCvId:guid}/versions", (Guid tailoredCvId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new ListMyCvVersionsQuery(user.UserId, tailoredCvId, Letter: false), ct))
            .WithName("ListMyTailoredCvVersions")
            .WithSummary("Lister les 20 dernières versions d'un CV adapté, les plus récentes en haut")
            .Produces<IReadOnlyList<CvVersionSummary>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        cvs.MapPost("/{tailoredCvId:guid}/versions/{versionId:guid}/restore", (
                Guid tailoredCvId, Guid versionId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(new RestoreTailoredCvVersionCommand(user.UserId, tailoredCvId, versionId), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("RestoreTailoredCvVersion")
            .WithSummary("Revenir à une version d'un CV adapté (gratuit) ; le retour crée une nouvelle version")
            .Produces<RestoreTailoredCvVersionResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-067.
        cvs.MapGet("/updates", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new ListMyTailoredCvUpdatesQuery(user.UserId), ct))
            .WithName("ListMyTailoredCvUpdates")
            .WithSummary("Lister les CV adaptés que le CV global peut mettre à jour")
            .Produces<IReadOnlyList<TailoredCvSummary>>();

        cvs.MapPost("/updates", (UpdateTailoredCvsRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(TailoredCvMappers.ToCommand(body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("UpdateTailoredCvs")
            .WithSummary("Reporter les ajouts et modifications du CV global dans les CV adaptés choisis (gratuit, sans IA)")
            .Produces<UpdateTailoredCvsResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        cvs.MapCoverLetters();
    }

    /// <summary>UC-062 : la lettre d'un CV adapté.</summary>
    private static void MapCoverLetters(this RouteGroupBuilder cvs)
    {
        cvs.MapPost("/{tailoredCvId:guid}/letter", async Task<Results<Accepted<RequestCoverLetterResponse>, ProblemHttpResult>> (
                Guid tailoredCvId,
                RequestCoverLetterRequest body,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(TailoredCvMappers.ToCommand(tailoredCvId, body, idempotencyKey!, user), ct);
                    return TypedResults.Accepted($"/api/v1/me/tailored-cvs/{tailoredCvId}/letter", response);
                })
            .RequireRateLimiting(RateLimitPolicies.AiJobsPerUser)
            .WithName("RequestCoverLetter")
            .WithSummary("Écrire (ou réécrire dans un autre ton) la lettre d'un CV adapté (2 crédits, Idempotency-Key)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        cvs.MapGet("/{tailoredCvId:guid}/letter", (Guid tailoredCvId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyCoverLetterQuery(user.UserId, tailoredCvId), ct))
            .WithName("GetMyCoverLetter")
            .WithSummary("Lire la lettre d'un CV adapté : en écriture, prête ou en échec")
            .Produces<CoverLetterReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        cvs.MapPut("/{tailoredCvId:guid}/letter", (
                Guid tailoredCvId, EditCoverLetterRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(TailoredCvMappers.ToCommand(tailoredCvId, body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("EditCoverLetter")
            .WithSummary("Enregistrer la lettre modifiée à la main (gratuit)")
            .Produces<EditCoverLetterResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        cvs.MapGet("/{tailoredCvId:guid}/letter/versions", (
                Guid tailoredCvId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new ListMyCvVersionsQuery(user.UserId, tailoredCvId, Letter: true), ct))
            .WithName("ListMyCoverLetterVersions")
            .WithSummary("Lister les 20 dernières versions de la lettre, les plus récentes en haut")
            .Produces<IReadOnlyList<CvVersionSummary>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        cvs.MapPost("/{tailoredCvId:guid}/letter/versions/{versionId:guid}/restore", (
                Guid tailoredCvId, Guid versionId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(new RestoreCoverLetterVersionCommand(user.UserId, tailoredCvId, versionId), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("RestoreCoverLetterVersion")
            .WithSummary("Revenir à une version de la lettre (gratuit) ; le retour crée une nouvelle version")
            .Produces<RestoreCoverLetterVersionResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}