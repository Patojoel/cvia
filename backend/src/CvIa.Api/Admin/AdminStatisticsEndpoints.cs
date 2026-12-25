using CvIa.Api.Admin.Mappers;
using CvIa.Application.Admin.Queries.GetAiCosts;
using CvIa.Application.Admin.Queries.GetBetaMetrics;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.Admin;

/// <summary>UC-083 et UC-085 : des nombres agrégés, en lecture seule.</summary>
internal static class AdminStatisticsEndpoints
{
    public static void MapAdminStatistics(this RouteGroupBuilder admin)
    {
        admin.MapGet("/ai-costs", async Task<Results<Ok<AiCostsReadModel>, ProblemHttpResult>> (
                DateTimeOffset? from, DateTimeOffset? to, string? groupBy, IQueryDispatcher queries, CancellationToken ct) =>
                    AiCostsMapper.ToQuery(from, to, groupBy) is { } query
                        ? TypedResults.Ok(await queries.Send(query, ct))
                        : NotUnderstood())
            .WithName("GetAiCosts")
            .WithSummary("Les coûts IA d'une période, par action, modèle, version de prompt, pays ou langue")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        admin.MapGet("/beta-metrics", async Task<Results<Ok<BetaMetricsReadModel>, ProblemHttpResult>> (
                DateTimeOffset? from, DateTimeOffset? to, string? countryCode, string? language, IQueryDispatcher queries,
                CancellationToken ct) =>
                    BetaMetricsMapper.ToQuery(from, to, countryCode, language) is { } query
                        ? TypedResults.Ok(await queries.Send(query, ct))
                        : NotUnderstood())
            .WithName("GetBetaMetrics")
            .WithSummary("Les indicateurs de la bêta, par pays et par langue de l'interface")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }

    private static ProblemHttpResult NotUnderstood() =>
        TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, detail: "Période ou filtre non compris.");
}