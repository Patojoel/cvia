using System.ComponentModel.DataAnnotations;

using CvIa.Api.Admin.Mappers;
using CvIa.Application.Admin.Queries.ListAdminAuditEntries;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.Admin;

/// <summary>UC-086 : le journal, en lecture seule (aucune route d'écriture).</summary>
internal static class AdminJournalEndpoints
{
    public static void MapAdminJournal(this RouteGroupBuilder admin)
    {
        admin.MapGet("/audit-entries", async Task<Results<Ok<AdminAuditEntriesReadModel>, ProblemHttpResult>> (
                string? action,
                [Range(1, int.MaxValue)] int? page,
                [Range(1, PageRequest.MaxSize)] int? size,
                IQueryDispatcher queries,
                CancellationToken ct) =>
                    ListAdminAuditEntriesMapper.ToQuery(action, page, size) is { } query
                        ? TypedResults.Ok(await queries.Send(query, ct))
                        : TypedResults.Problem(statusCode: StatusCodes.Status400BadRequest, detail: "Filtre non compris."))
            .WithName("ListAdminAuditEntries")
            .WithSummary("Lire le journal des actions d'administration, du plus récent au plus ancien")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}