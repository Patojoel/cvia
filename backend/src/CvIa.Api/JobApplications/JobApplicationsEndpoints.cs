using CvIa.Api.Billing;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.JobApplications;
using CvIa.Application.JobApplications.Commands.DeleteApplication;
using CvIa.Application.JobApplications.Commands.HideOffer;
using CvIa.Application.JobApplications.Commands.RequestWrittenMessage;
using CvIa.Application.JobApplications.Queries.GetApplicationDraft;
using CvIa.Application.JobApplications.Queries.GetFollowUpDraft;
using CvIa.Application.JobApplications.Queries.GetMyApplication;
using CvIa.Application.JobApplications.Queries.GetMyWrittenMessage;
using CvIa.Application.JobApplications.Queries.ListMyApplications;
using CvIa.Application.JobApplications.Queries.ListMyOffers;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.JobApplications;

/// <summary>UC-090 à UC-092 : postuler, suivre, relancer, gratuitement. UC-098 : faire écrire le message, pour 1 crédit.</summary>
public static class JobApplicationsEndpoints
{
    public static IEndpointRouteBuilder MapJobApplications(this IEndpointRouteBuilder api)
    {
        // UC-113 : une ligne par offre, de l'annonce à la réponse ; l'écran filtre lui-même.
        var offers = api.MapGroup("/me/offers").WithTags("MyOffers").RequireAuthorization().RequireRateLimiting(RateLimitPolicies.MyOffersPerUser);
        offers.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) => queries.Send(new ListMyOffersQuery(user.UserId), ct))
            .WithName("ListMyOffers")
            .WithSummary("Lister toutes ses offres, trouvées, reçues ou données, avec l'étape de chacune (500 au plus)")
            .Produces<IReadOnlyList<MyOfferReadModel>>();

        offers.MapDelete("/{offerId:guid}", async Task<NoContent> (Guid offerId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new HideOfferCommand(user.UserId, offerId), ct);
                    return TypedResults.NoContent();
                })
            .WithName("HideOffer")
            .WithSummary("Retirer une offre de son tableau ; ni son CV ni sa candidature ne sont supprimés")
            .ProducesProblem(StatusCodes.Status404NotFound);

        // UC-090 R4 : composé des faits du CV et de l'offre, sans IA.
        api.MapGet("/me/job-offers/{offerId:guid}/application-draft", (
                Guid offerId, Guid? tailoredCvId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetApplicationDraftQuery(user.UserId, offerId, tailoredCvId), ct))
            .WithTags("JobApplications")
            .RequireAuthorization()
            .WithName("GetApplicationDraft")
            .WithSummary("Proposer le message et le destinataire d'une candidature")
            .Produces<ApplicationDraftReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        // UC-098 : 1 crédit réservé au clic, rendu en cas d'échec.
        api.MapPost("/me/job-offers/{offerId:guid}/written-messages", async Task<Results<Accepted<RequestWrittenMessageResponse>, ProblemHttpResult>> (
                Guid offerId,
                RequestWrittenMessageRequest body,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(JobApplicationMappers.ToCommand(offerId, body, idempotencyKey!, user), ct);
                    return TypedResults.Accepted($"/api/v1/me/written-messages/{response.MessageId}", response);
                })
            .WithTags("JobApplications")
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.AiJobsPerUser)
            .WithName("RequestWrittenMessage")
            .WithSummary("Faire écrire le message d'une candidature (1 crédit ; en-tête Idempotency-Key obligatoire)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        api.MapGet("/me/written-messages/{messageId:guid}", (Guid messageId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyWrittenMessageQuery(user.UserId, messageId), ct))
            .WithTags("JobApplications")
            .RequireAuthorization()
            .WithName("GetMyWrittenMessage")
            .WithSummary("Lire un message écrit : en cours, prêt ou en échec")
            .Produces<WrittenMessageReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        var applications = api.MapGroup("/me/applications").WithTags("JobApplications").RequireAuthorization();

        // UC-090 : le candidat a envoyé lui-même. Le même « sendId » renvoyé rend la même réponse.
        applications.MapPost("", async (SendApplicationRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var response = await commands.Send(JobApplicationMappers.ToCommand(body, user), ct);
                    return TypedResults.Created($"/api/v1/me/applications/{response.ApplicationId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.ApplicationsPerUser)
            .WithName("SendApplication")
            .WithSummary("Noter une candidature envoyée par e-mail ou par WhatsApp")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        applications.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new ListMyApplicationsQuery(user.UserId), ct))
            .WithName("ListMyApplications")
            .WithSummary("Suivre ses candidatures : à envoyer et envoyées")
            .Produces<ApplicationsReadModel>();

        applications.MapGet("/{applicationId:guid}", (Guid applicationId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyApplicationQuery(user.UserId, applicationId), ct))
            .WithName("GetMyApplication")
            .WithSummary("Lire une candidature : envois, étapes et note")
            .Produces<ApplicationReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        applications.MapGet("/{applicationId:guid}/follow-up-draft", (
                Guid applicationId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetFollowUpDraftQuery(user.UserId, applicationId), ct))
            .WithName("GetFollowUpDraft")
            .WithSummary("Proposer le message d'une relance")
            .Produces<ApplicationDraftReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        applications.MapPost("/{applicationId:guid}/follow-ups", (
                Guid applicationId, SendFollowUpRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(JobApplicationMappers.ToCommand(applicationId, body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.ApplicationsPerUser)
            .WithName("SendFollowUp")
            .WithSummary("Noter une relance envoyée (24 h entre deux envois, 3 relances au plus)")
            .Produces<ApplicationSentResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        applications.MapPost("/{applicationId:guid}/steps", (
                Guid applicationId, RecordApplicationStepRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(JobApplicationMappers.ToCommand(applicationId, body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("RecordApplicationStep")
            .WithSummary("Noter une étape : entretien, refusée, acceptée, ou de nouveau en attente")
            .Produces<ApplicationChangedResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        applications.MapPut("/{applicationId:guid}/note", (
                Guid applicationId, WriteApplicationNoteRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(JobApplicationMappers.ToCommand(applicationId, body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("WriteApplicationNote")
            .WithSummary("Écrire sa note sur une candidature")
            .Produces<ApplicationChangedResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        applications.MapDelete("/{applicationId:guid}", async (
                Guid applicationId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new DeleteApplicationCommand(user.UserId, applicationId), ct);
                    return TypedResults.NoContent();
                })
            .WithName("DeleteApplication")
            .WithSummary("Supprimer une candidature du suivi (un e-mail déjà parti reste chez l'employeur)")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return api;
    }
}