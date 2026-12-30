using System.ComponentModel.DataAnnotations;

using CvIa.Api.Billing;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.JobSearches.Commands.OpenFoundOffer;
using CvIa.Application.JobSearches.Commands.RequestJobSearch;
using CvIa.Application.JobSearches.Queries.GetJobSearchOptions;
using CvIa.Application.JobSearches.Queries.GetMyJobSearch;
using CvIa.Application.JobSearches.Queries.ListMyJobSearches;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.JobSearches;

public static class JobSearchesEndpoints
{
    /// <summary>UC-096 : chercher des offres proches de son CV.</summary>
    public static IEndpointRouteBuilder MapJobSearches(this IEndpointRouteBuilder api)
    {
        var searches = api.MapGroup("/me/job-searches").WithTags("JobSearches").RequireAuthorization();

        searches.MapGet("/options", (
                ICurrentUser user,
                IQueryDispatcher queries,
                CancellationToken ct,
                [RegularExpression("^(fr|en)$")] string language = "fr",
                Guid? tailoredCvId = null) =>
                queries.Send(new GetJobSearchOptionsQuery(user.UserId, tailoredCvId, language), ct))
            .WithName("GetJobSearchOptions")
            .WithSummary("Lire ce qu'on propose de chercher : métiers du CV, villes, prix, et si la recherche est ouverte")
            .Produces<JobSearchOptionsReadModel>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Le prix demandé est réservé ; seules les offres trouvées sont payées, le reste est rendu (UC-112 R2). La même recherche de moins de 24 h répond 200, sans crédit (R10).
        searches.MapPost("", async Task<Results<Accepted<RequestJobSearchResponse>, Ok<RequestJobSearchResponse>, ProblemHttpResult>> (
                RequestJobSearchRequest body,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(JobSearchMappers.ToCommand(body, idempotencyKey!, user), ct);
                    return response.IsReused
                        ? TypedResults.Ok(response)
                        : TypedResults.Accepted($"/api/v1/me/job-searches/{response.SearchId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.JobSearchesPerUser)
            .WithName("RequestJobSearch")
            .WithSummary("Chercher 10 ou 20 offres proches de son CV, dans un pays ou à distance (5 ou 10 crédits, Idempotency-Key)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        searches.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new ListMyJobSearchesQuery(user.UserId), ct))
            .WithName("ListMyJobSearches")
            .WithSummary("Lister ses recherches d'offres des 2 derniers mois")
            .Produces<IReadOnlyList<JobSearchSummary>>();

        searches.MapGet("/{searchId:guid}", (Guid searchId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyJobSearchQuery(user.UserId, searchId), ct))
            .WithName("GetMyJobSearch")
            .WithSummary("Lire une recherche : en cours, prête avec ses offres rangées, ou en échec avec son code")
            .Produces<JobSearchReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // R8 : gratuit ; l'offre garde l'id du résultat, l'ouvrir deux fois rend la même. Compte dans les 20 offres du jour (UC-050 R6).
        searches.MapPost("/{searchId:guid}/results/{resultId:guid}/offer", async Task<Accepted<SubmitJobOfferResponse>> (
                Guid searchId, Guid resultId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var response = await commands.Send(new OpenFoundOfferCommand(user.UserId, searchId, resultId), ct);
                    return TypedResults.Accepted($"/api/v1/me/job-offers/{response.OfferId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.JobOffersPerUser)
            .WithName("OpenFoundOffer")
            .WithSummary("Ajouter une offre trouvée à ses offres (gratuit)")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return api;
    }
}