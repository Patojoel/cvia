using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.DataExport.Queries.ExportMyData;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.DataExport;

public static class DataExportEndpoints
{
    public static IEndpointRouteBuilder MapDataExport(this IEndpointRouteBuilder api)
    {
        api.MapGet("/me/data-export", async (ICurrentUser user, IQueryDispatcher queries, HttpResponse response, CancellationToken ct) =>
            {
                var file = await queries.Send(new ExportMyDataQuery(user.UserId), ct);
                response.Headers.CacheControl = "no-store";
                return TypedResults.File(file.Content, "application/zip", file.FileName);
            })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.DataExportsPerUser)
            .WithTags("Me")
            .WithName("ExportMyData")
            .WithSummary("Télécharger toutes les données de son compte (ZIP)")
            .Produces<FileContentHttpResult>(StatusCodes.Status200OK, "application/zip")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        return api;
    }
}