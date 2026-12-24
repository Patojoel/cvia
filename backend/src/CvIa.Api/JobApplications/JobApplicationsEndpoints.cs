using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.JobApplications;
using CvIa.Application.JobApplications.Commands.DeleteApplication;
using CvIa.Application.JobApplications.Queries.GetApplicationDraft;
using CvIa.Application.JobApplications.Queries.GetFollowUpDraft;
using CvIa.Application.JobApplications.Queries.GetMyApplication;
using CvIa.Application.JobApplications.Queries.ListMyApplications;
using CvIa.Application.Shared;

namespace CvIa.Api.JobApplications;

/// <summary>UC-090 à UC-092 : postuler, suivre, relancer. Tout est gratuit.</summary>
public static class JobApplicationsEndpoints
{
    public static IEndpointRouteBuilder MapJobApplications(this IEndpointRouteBuilder api)
    {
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

        var applications = api.MapGroup("/me/applications").WithTags("JobApplications").RequireAuthorization();

        // UC-090 : par e-mail, le message part avant la réponse. Le même « sendId » renvoyé ne fait rien repartir.
        applications.MapPost("", async (SendApplicationRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var response = await commands.Send(JobApplicationMappers.ToCommand(body, user), ct);
                    return TypedResults.Created($"/api/v1/me/applications/{response.ApplicationId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.ApplicationsPerUser)
            .WithName("SendApplication")
            .WithSummary("Postuler à une offre, par e-mail, ou noter un envoi fait par WhatsApp ou sur leur site")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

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
            .WithSummary("Relancer un employeur (24 h entre deux envois, 3 relances au plus)")
            .Produces<ApplicationSentResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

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