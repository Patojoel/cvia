using System.ComponentModel.DataAnnotations;

using CvIa.Api.Billing;
using CvIa.Api.Cv.Mappers;
using CvIa.Api.Cv.Requests;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Ai.Queries.GetMyAiJob;
using CvIa.Application.Cv.Commands.CompleteCvDraft;
using CvIa.Application.Cv.Commands.ConfirmCvImport;
using CvIa.Application.Cv.Commands.CreateGlobalCv;
using CvIa.Application.Cv.Commands.DeleteGlobalCv;
using CvIa.Application.Cv.Commands.EditGlobalCv;
using CvIa.Application.Cv.Commands.RequestCvImprovement;
using CvIa.Application.Cv.Commands.RewriteText;
using CvIa.Application.Cv.Commands.SaveCvDraft;
using CvIa.Application.Cv.Commands.StartCvImport;
using CvIa.Application.Cv.Commands.SuggestJobChoices;
using CvIa.Application.Cv.Commands.TranscribeAudio;
using CvIa.Application.Cv.Queries.GetMyCvChoices;
using CvIa.Application.Cv.Queries.GetMyCvDraft;
using CvIa.Application.Cv.Queries.GetMyCvImport;
using CvIa.Application.Cv.Queries.GetMyCvImprovement;
using CvIa.Application.Cv.Queries.GetMyGlobalCv;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.Cv;

public static class CvEndpoints
{
    public static IEndpointRouteBuilder MapCv(this IEndpointRouteBuilder api)
    {
        var cv = api.MapGroup("/me/cv").WithTags("Cv").RequireAuthorization();

        // UC-035 : le score se calcule à la lecture (R10). Pas encore de CV : 404 GLOBAL_CV_NOT_FOUND.
        cv.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyGlobalCvQuery(user.UserId), ct))
            .WithName("GetMyGlobalCv")
            .WithSummary("Lire son CV global, sa version et son score sur 100 avec 3 à 5 conseils")
            .Produces<GlobalCvReadModel>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // UC-038 : gratuit, sans IA ; le même envoi répété rend le même CV (R6).
        cv.MapPost("", async (CreateGlobalCvRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                TypedResults.Created("/api/v1/me/cv", await commands.Send(CvMappers.ToCommand(body, user), ct)))
            .WithName("CreateGlobalCv")
            .WithSummary("Créer son CV global avec ses propres réponses (gratuit, sans IA)")
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // UC-039 : les réponses proposées dépendent du pays du compte (R7).
        cv.MapGet("/choices", (
                [Required, RegularExpression("^(fr|en)$")] string language, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyCvChoicesQuery(user.UserId, language), ct))
            .WithName("GetMyCvChoices")
            .WithSummary("Lire les réponses proposées dans son pays : métiers, tâches, atouts, villes, diplômes et langues")
            .Produces<CvChoicesReadModel>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        // UC-036 : enregistrement automatique, gratuit ; une version dépassée répond 409 (R11).
        cv.MapPut("", (EditGlobalCvRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(CvMappers.ToCommand(body, user), ct))
            .WithName("EditGlobalCv")
            .WithSummary("Enregistrer son CV global modifié à la main (version lue obligatoire)")
            .Produces<EditGlobalCvResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        cv.MapDelete("", (ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(new DeleteGlobalCvCommand(user.UserId), ct))
            .WithName("DeleteGlobalCv")
            .WithSummary("Supprimer son CV global, sa photo et sa mise en page (l'identité reste pour le prochain)")
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .Produces<DeleteGlobalCvResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        MapDraft(cv);
        MapAssistant(cv);
        MapImports(cv);
        MapImprovements(cv);
        CvPhotoEndpoints.MapPhoto(cv);

        // La tâche IA d'un cas d'usage : le front la relit jusqu'à sa fin.
        api.MapGet("/me/ai-jobs/{jobId:guid}", (Guid jobId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyAiJobQuery(user.UserId, jobId), ct))
            .RequireAuthorization()
            .WithTags("AiJobs")
            .WithName("GetMyAiJob")
            .WithSummary("Lire le statut d'une tâche IA (pending, succeeded, failed)")
            .Produces<AiJobReadModel>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
        return api;
    }

    private static void MapDraft(RouteGroupBuilder cv)
    {
        // UC-031 R2 : jamais 404, un parcours pas commencé est un brouillon vide.
        cv.MapGet("/draft", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyCvDraftQuery(user.UserId), ct))
            .WithName("GetMyCvDraft")
            .WithSummary("Lire le brouillon du parcours guidé")
            .Produces<CvDraftReadModel>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        cv.MapPut("/draft", (SaveCvDraftRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(CvMappers.ToCommand(body, user), ct))
            .WithName("SaveCvDraft")
            .WithSummary("Enregistrer les réponses du parcours guidé et la question atteinte")
            .Produces<SaveCvDraftResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // UC-031 R4 : 3 crédits réservés au clic, débités si la création réussit.
        cv.MapPost("/draft/complete", async Task<Results<Accepted<CompleteCvDraftResponse>, ProblemHttpResult>> (
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(new CompleteCvDraftCommand(user.UserId, idempotencyKey!), ct);
                    return TypedResults.Accepted($"/api/v1/me/ai-jobs/{response.JobId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.AiJobsPerUser)
            .WithName("CompleteCvDraft")
            .WithSummary("Créer son CV global à partir du parcours guidé (3 crédits, en-tête Idempotency-Key obligatoire)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }

    private static void MapAssistant(RouteGroupBuilder cv)
    {
        // UC-093 : gratuit ; un métier déjà demandé répond sans l'IA (R5).
        cv.MapPost("/choices/job", (SuggestJobChoicesRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(CvMappers.ToCommand(body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.JobChoicesPerUser)
            .WithName("SuggestJobChoices")
            .WithSummary("Proposer les tâches, compétences et diplômes d'un métier ; listes vides si ce n'en est pas un")
            .Produces<SuggestJobChoicesResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // UC-032 : comprise dans le prix du parcours (R5), proposée et jamais appliquée par le serveur (R6).
        cv.MapPost("/rewrites", (RewriteTextRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(CvMappers.ToCommand(body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.AssistantPerUser)
            .WithName("RewriteText")
            .WithSummary("Proposer une reformulation d'une réponse (résumé ou missions)")
            .Produces<RewriteTextResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // UC-033 : multipart, champ « audio » (3 Mo) et champ « language » (fr ou en). L'enregistrement n'est pas gardé.
        cv.MapPost("/transcriptions", async (HttpRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var (audio, form) = await Uploads.Audio(request, ct);
                    var language = form["language"].ToString() == "en" ? "en" : "fr";
                    return await commands.Send(new TranscribeAudioCommand(user.UserId, audio, language), ct);
                })
            .DisableAntiforgery()
            .RequireRateLimiting(RateLimitPolicies.AssistantPerUser)
            .WithName("TranscribeAudio")
            .WithSummary("Transcrire une réponse vocale (2 minutes au plus)")
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<TranscribeAudioResponse>()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static void MapImports(RouteGroupBuilder cv)
    {
        // UC-034 : multipart, champ « file » (10 Mo) ; type lu sur le contenu (R8) ; 3 crédits réservés.
        cv.MapPost("/imports", async Task<Results<Accepted<StartCvImportResponse>, ProblemHttpResult>> (
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                HttpRequest request,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var (content, _) = await Uploads.Document(request, ct);
                    var response = await commands.Send(new StartCvImportCommand(user.UserId, idempotencyKey!, content), ct);
                    return TypedResults.Accepted($"/api/v1/me/ai-jobs/{response.JobId}", response);
                })
            .DisableAntiforgery()
            .RequireRateLimiting(RateLimitPolicies.AiJobsPerUser)
            .WithName("StartCvImport")
            .WithSummary("Importer un ancien CV : PDF, Word ou photo (3 crédits, en-tête Idempotency-Key obligatoire)")
            .Accepts<IFormFile>("multipart/form-data")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        cv.MapGet("/imports/{importId:guid}", (Guid importId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyCvImportQuery(user.UserId, importId), ct))
            .WithName("GetMyCvImport")
            .WithSummary("Lire ce qu'un import a trouvé, à vérifier avant d'enregistrer")
            .Produces<CvImportReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // UC-034 R9 : gratuit ; un seul CV global (R1).
        cv.MapPost("/imports/{importId:guid}/confirm", async (
                Guid importId, ConfirmCvImportRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var response = await commands.Send(CvMappers.ToCommand(importId, body, user), ct);
                    return TypedResults.Created("/api/v1/me/cv", response);
                })
            .WithName("ConfirmCvImport")
            .WithSummary("Enregistrer l'import vérifié comme CV global (gratuit)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static void MapImprovements(RouteGroupBuilder cv)
    {
        // UC-047 : 1 crédit pour une section, 2 pour plusieurs ; réservés au clic, débités quand les propositions sont prêtes.
        cv.MapPost("/improvements", async Task<Results<Accepted<RequestCvImprovementResponse>, ProblemHttpResult>> (
                RequestCvImprovementRequest body,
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
            .WithName("RequestCvImprovement")
            .WithSummary("Faire améliorer des sections du CV global par l'IA (1 ou 2 crédits, en-tête Idempotency-Key obligatoire)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        cv.MapGet("/improvements/{improvementId:guid}", (Guid improvementId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyCvImprovementQuery(user.UserId, improvementId), ct))
            .WithName("GetMyCvImprovement")
            .WithSummary("Lire les propositions d'une amélioration, à garder ou non")
            .Produces<CvImprovementReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}