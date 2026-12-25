using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.JobAlerts.Commands.DeleteJobAlert;
using CvIa.Application.JobAlerts.Commands.OpenAlertOffer;
using CvIa.Application.JobAlerts.Commands.SaveJobAlert;
using CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.JobAlerts;

/// <summary>UC-103 : recevoir les nouvelles offres proches de son CV, gratuitement.</summary>
public static class JobAlertsEndpoints
{
    public static IEndpointRouteBuilder MapJobAlerts(this IEndpointRouteBuilder api)
    {
        var alerts = api.MapGroup("/me/job-alerts").WithTags("JobAlerts").RequireAuthorization();

        alerts.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) => queries.Send(new ListMyJobAlertsQuery(user.UserId), ct))
            .WithName("ListMyJobAlerts")
            .WithSummary("Lire ses alertes et les offres reçues ces 30 derniers jours")
            .Produces<JobAlertsReadModel>();

        alerts.MapPut("/{alertId:guid}", (
                Guid alertId, SaveJobAlertRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(new SaveJobAlertCommand(user.UserId, alertId, body.Job, body.Town, body.ContractType, body.MinLevel), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("SaveJobAlert")
            .WithSummary("Créer une alerte d'offres ou changer ses critères (3 au plus, gratuit)")
            .Produces<SaveJobAlertResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        alerts.MapDelete("/{alertId:guid}", async Task<NoContent> (Guid alertId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    await commands.Send(new DeleteJobAlertCommand(user.UserId, alertId), ct);
                    return TypedResults.NoContent();
                })
            .WithName("DeleteJobAlert")
            .WithSummary("Arrêter une alerte : elle est supprimée avec les offres qu'elle a trouvées")
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Gratuit ; l'offre garde l'id de l'offre reçue, l'ouvrir deux fois rend la même. Compte dans les 20 offres du jour (UC-050 R6).
        alerts.MapPost("/offers/{alertOfferId:guid}/offer", async Task<Accepted<SubmitJobOfferResponse>> (
                Guid alertOfferId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var response = await commands.Send(new OpenAlertOfferCommand(user.UserId, alertOfferId), ct);
                    return TypedResults.Accepted($"/api/v1/me/job-offers/{response.OfferId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.JobOffersPerUser)
            .WithName("OpenAlertOffer")
            .WithSummary("Ajouter une offre reçue à ses offres, pour adapter son CV (gratuit)")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return api;
    }
}