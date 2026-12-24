using CvIa.Api.Cv.Mappers;
using CvIa.Api.Cv.Requests;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Cv.Commands.AnswerOfferQuestions;
using CvIa.Application.Cv.Commands.RequestOfferComparison;
using CvIa.Application.Cv.Queries.GetMyOfferComparison;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.Cv;

/// <summary>UC-068 : ce que l'offre demande face au CV global, et les réponses du candidat. Tout est gratuit.</summary>
public static class OfferComparisonsEndpoints
{
    public static IEndpointRouteBuilder MapOfferComparisons(this IEndpointRouteBuilder api)
    {
        var offers = api.MapGroup("/me/job-offers/{offerId:guid}").WithTags("OfferComparisons").RequireAuthorization();

        offers.MapPost("/comparison", async Task<Accepted<RequestOfferComparisonResponse>> (
                Guid offerId, RequestOfferComparisonRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                {
                    var response = await commands.Send(TailoredCvMappers.ToCommand(offerId, body, user), ct);
                    return TypedResults.Accepted($"/api/v1/me/job-offers/{response.OfferId}/comparison", response);
                })
            .RequireRateLimiting(RateLimitPolicies.OfferComparisonsPerUser)
            .WithName("RequestOfferComparison")
            .WithSummary("Comparer une offre à son CV global (gratuit) ; rend la comparaison existante si rien n'a changé")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        offers.MapGet("/comparison", (Guid offerId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyOfferComparisonQuery(user.UserId, offerId), ct))
            .WithName("GetMyOfferComparison")
            .WithSummary("Lire ce que l'offre demande : ce qui est dans le CV, ce qui reste à préciser et les réponses données")
            .Produces<OfferComparisonReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        offers.MapPut("/answers", (
                Guid offerId, AnswerOfferQuestionsRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(TailoredCvMappers.ToCommand(offerId, body, user), ct))
            .RequireRateLimiting(RateLimitPolicies.CvEditsPerUser)
            .WithName("AnswerOfferQuestions")
            .WithSummary("Répondre aux questions de l'offre (gratuit) ; un oui entre au CV global")
            .Produces<AnswerOfferQuestionsResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return api;
    }
}