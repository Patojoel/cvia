using CvIa.Api.Billing;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.JobAlerts.Commands.DeleteJobAlert;
using CvIa.Application.JobAlerts.Commands.ObtainAlertOffers;
using CvIa.Application.JobAlerts.Commands.OpenAlertOffer;
using CvIa.Application.JobAlerts.Commands.SaveJobAlert;
using CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.JobSearches.Commands.ObtainOffers;
using CvIa.Application.JobSearches.Queries.GetMyJobSearch;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.JobAlerts;

/// <summary>UC-103, UC-121 A1 à A3 : recevoir les offres de la nuit proches de son CV, et acheter les autres.</summary>
public static class JobAlertsEndpoints
{
    public static IEndpointRouteBuilder MapJobAlerts(this IEndpointRouteBuilder api)
    {
        var alerts = api.MapGroup("/me/job-alerts").WithTags("JobAlerts").RequireAuthorization();

        alerts.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) => queries.Send(new ListMyJobAlertsQuery(user.UserId), ct))
            .WithName("ListMyJobAlerts")
            .RequireRateLimiting(RateLimitPolicies.JobSearchReadsPerUser)
            .WithSummary("Lire ses alertes, les autres offres à acheter et les offres reçues ces 30 derniers jours")
            .Produces<JobAlertsReadModel>()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        alerts.MapPut("/{alertId:guid}", (
                Guid alertId, SaveJobAlertRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(new SaveJobAlertCommand(user.UserId, alertId, body.Job, body.Town, body.ContractType, body.MinLevel), ct))
            // Changer une alerte recompte la base : la même limite que le compte gratuit.
            .RequireRateLimiting(RateLimitPolicies.JobSearchCountsPerUser)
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

        // Un achat comme POST /me/job-searches (201, ou 200 s'il est déjà fait), sur les seules annonces de la nuit de cette alerte.
        alerts.MapPost("/{alertId:guid}/searches", async Task<Results<Created<JobSearchReadModel>, Ok<JobSearchReadModel>, ProblemHttpResult>> (
                Guid alertId,
                ObtainAlertOffersRequest body,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                IQueryDispatcher queries,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(
                        new ObtainAlertOffersCommand(user.UserId, alertId, body.Id, idempotencyKey!, body.Offers), ct);
                    var search = await queries.Send(new GetMyJobSearchQuery(user.UserId, response.SearchId), ct);
                    return response.Outcome == ObtainOutcome.Given
                        ? TypedResults.Created($"/api/v1/me/job-searches/{response.SearchId}", search)
                        : TypedResults.Ok(search);
                })
            .RequireRateLimiting(RateLimitPolicies.JobSearchesPerUser)
            .WithName("ObtainAlertOffers")
            .WithSummary("Acheter les autres offres de la nuit d'une alerte (1 crédit pour 2 offres, Idempotency-Key)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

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