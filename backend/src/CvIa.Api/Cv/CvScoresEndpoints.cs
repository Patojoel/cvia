using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Cv.Commands.RequestGlobalCvScore;
using CvIa.Application.Cv.Commands.RequestTailoredCvScore;
using CvIa.Application.Cv.Queries.GetMyGlobalCvScore;
using CvIa.Application.Cv.Queries.GetMyTailoredCvScore;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.Cv;

/// <summary>UC-094 et UC-095 : le score d'un CV adapté face à son offre, et la note du CV global. Gratuits.</summary>
public static class CvScoresEndpoints
{
    public static IEndpointRouteBuilder MapCvScores(this IEndpointRouteBuilder api)
    {
        var scores = api.MapGroup("/me").WithTags("CvScores").RequireAuthorization();

        scores.MapPost("/cv/score", async Task<Accepted<RequestGlobalCvScoreResponse>> (ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                TypedResults.Accepted("/api/v1/me/cv/score", await commands.Send(new RequestGlobalCvScoreCommand(user.UserId), ct)))
            .RequireRateLimiting(RateLimitPolicies.CvScoresPerUser)
            .WithName("RequestGlobalCvScore")
            .WithSummary("Calculer la note de son CV global (gratuit) ; rend le calcul existant si rien n'a changé")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        scores.MapGet("/cv/score", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyGlobalCvScoreQuery(user.UserId), ct))
            .WithName("GetMyGlobalCvScore")
            .WithSummary("Lire la note de son CV global, ses parties et ce qui est à reprendre")
            .Produces<GlobalCvScoreReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        scores.MapPost("/tailored-cvs/{id:guid}/score", async Task<Accepted<RequestTailoredCvScoreResponse>> (
                Guid id, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                TypedResults.Accepted($"/api/v1/me/tailored-cvs/{id}/score", await commands.Send(new RequestTailoredCvScoreCommand(user.UserId, id), ct)))
            .RequireRateLimiting(RateLimitPolicies.CvScoresPerUser)
            .WithName("RequestTailoredCvScore")
            .WithSummary("Calculer le score d'un CV adapté face à son offre (gratuit) ; rend le calcul existant si rien n'a changé")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        scores.MapGet("/tailored-cvs/{id:guid}/score", (Guid id, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyTailoredCvScoreQuery(user.UserId, id), ct))
            .WithName("GetMyTailoredCvScore")
            .WithSummary("Lire le score d'un CV adapté et celui du CV global sur la même grille")
            .Produces<TailoredCvScoreReadModel>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return api;
    }
}