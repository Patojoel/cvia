using System.ComponentModel.DataAnnotations;

using CvIa.Api.Billing;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.JobSearches.Commands.CountJobSearch;
using CvIa.Application.JobSearches.Commands.ObtainOffers;
using CvIa.Application.JobSearches.Commands.OpenFoundOffer;
using CvIa.Application.JobSearches.Commands.RequestElsewhereSearch;
using CvIa.Application.JobSearches.Commands.RequestJobSearchRanking;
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
            .WithSummary("Lire ce qu'on propose de chercher : métiers du CV, villes, prix, pays prêts, limites restantes, et si la recherche ailleurs est ouverte")
            .Produces<JobSearchOptionsReadModel>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // UC-121 R1 : gratuit, seulement des nombres. Un compte à zéro est noté, rien d'autre n'est écrit.
        searches.MapPost("/count", (CountJobSearchRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(JobSearchMappers.ToCommand(body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.JobSearchCountsPerUser)
            .WithName("CountJobSearch")
            .WithSummary("Compter gratuitement les offres de notre base qui correspondent, et dire les prix")
            .Produces<JobSearchCountReadModel>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // Pays prêt : les offres sont données et débitées (201). Sinon le prix est réservé et le fournisseur cherche (202). Une demande déjà
        // faite, ou la même recherche de moins de 24 h chez le fournisseur, répond 200 sans crédit. La recherche entière est toujours rendue.
        searches.MapPost("", async Task<Results<Created<JobSearchReadModel>, Accepted<JobSearchReadModel>, Ok<JobSearchReadModel>, ProblemHttpResult>> (
                RequestJobSearchRequest body,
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

                    var response = await commands.Send(JobSearchMappers.ToCommand(body, idempotencyKey!, user), ct);
                    var search = await queries.Send(new GetMyJobSearchQuery(user.UserId, response.SearchId), ct);
                    var url = $"/api/v1/me/job-searches/{response.SearchId}";
                    return response.Outcome switch
                    {
                        ObtainOutcome.Given => TypedResults.Created(url, search),
                        ObtainOutcome.Searching => TypedResults.Accepted(url, search),
                        _ => TypedResults.Ok(search),
                    };
                })
            .RequireRateLimiting(RateLimitPolicies.JobSearchesPerUser)
            .WithName("RequestJobSearch")
            .WithSummary("Obtenir de 1 à 20 offres dans un pays prêt, ou en chercher 10 ou 20 ailleurs (1 crédit pour 2 offres, Idempotency-Key)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // UC-121 R8 : une fois par recherche, la différence du prix est réservée ; ce qui n'est pas trouvé est rendu.
        searches.MapPost("/{searchId:guid}/elsewhere", async Task<Results<Accepted<RequestElsewhereSearchResponse>, ProblemHttpResult>> (
                Guid searchId,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(new RequestElsewhereSearchCommand(user.UserId, searchId, idempotencyKey!), ct);
                    return TypedResults.Accepted($"/api/v1/me/job-searches/{searchId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.JobSearchesPerUser)
            .WithName("RequestElsewhereSearch")
            .WithSummary("Chercher ailleurs les offres qui manquent à une recherche (Idempotency-Key, crédits réservés au prix du total)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // UC-121 R6 : gratuit, seulement après un tri raté.
        searches.MapPost("/{searchId:guid}/ranking", async Task<Results<Accepted<RequestJobSearchRankingResponse>, ProblemHttpResult>> (
                Guid searchId,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                {
                    if (!IdempotencyKeys.IsValid(idempotencyKey))
                    {
                        return IdempotencyKeys.Missing();
                    }

                    var response = await commands.Send(new RequestJobSearchRankingCommand(user.UserId, searchId, idempotencyKey!), ct);
                    return TypedResults.Accepted($"/api/v1/me/job-searches/{searchId}", response);
                })
            .RequireRateLimiting(RateLimitPolicies.JobSearchesPerUser)
            .WithName("RequestJobSearchRanking")
            .WithSummary("Retrier les offres d'une recherche après un tri raté (gratuit, Idempotency-Key)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        searches.MapGet("", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new ListMyJobSearchesQuery(user.UserId), ct))
            .RequireRateLimiting(RateLimitPolicies.JobSearchReadsPerUser)
            .WithName("ListMyJobSearches")
            .WithSummary("Lister ses recherches d'offres des 2 derniers mois")
            .Produces<IReadOnlyList<JobSearchSummary>>()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        searches.MapGet("/{searchId:guid}", (Guid searchId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyJobSearchQuery(user.UserId, searchId), ct))
            .RequireRateLimiting(RateLimitPolicies.JobSearchReadsPerUser)
            .WithName("GetMyJobSearch")
            .WithSummary("Lire une recherche : en cours, prête avec ses offres rangées, ou en échec avec son code")
            .Produces<JobSearchReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // R8 : gratuit ; l'offre garde l'id du résultat, l'ouvrir deux fois rend la même. Compte dans les 20 offres du jour (UC-050 R6).
        // UC-121 R7 : la fiche d'une annonce de notre base est déjà là (201) ; sinon le texte est lu (202).
        searches.MapPost("/{searchId:guid}/results/{resultId:guid}/offer", async Task<Results<Created<SubmitJobOfferResponse>, Accepted<SubmitJobOfferResponse>>> (
                Guid searchId, Guid resultId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var response = await commands.Send(new OpenFoundOfferCommand(user.UserId, searchId, resultId), ct);
                    var url = $"/api/v1/me/job-offers/{response.OfferId}";
                    return response.JobId is null ? TypedResults.Created(url, response) : TypedResults.Accepted(url, response);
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