using CvIa.Api.Admin.Mappers;
using CvIa.Api.Admin.Requests;
using CvIa.Api.Billing;
using CvIa.Application.Billing.Commands.AdjustCredits;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CvIa.Api.Admin;

/// <summary>UC-076 : la correction du solde d'un compte.</summary>
internal static class AdminCreditsEndpoints
{
    public static void MapAdminCredits(this RouteGroupBuilder admin)
    {
        admin.MapPost("/accounts/{userId:guid}/credit-adjustments", async Task<Results<Created<AdjustCreditsResponse>, ProblemHttpResult>> (
                Guid userId,
                [FromHeader(Name = IdempotencyKeys.HeaderName)] string? idempotencyKey,
                AdjustCreditsRequest body,
                ICurrentUser user,
                ICommandDispatcher commands,
                CancellationToken ct) =>
                    IdempotencyKeys.IsValid(idempotencyKey)
                        ? TypedResults.Created(
                            (string?)null, await commands.Send(AdjustCreditsMapper.ToCommand(userId, idempotencyKey!, body, user), ct))
                        : IdempotencyKeys.Missing())
            .WithName("AdjustCredits")
            .WithSummary("Ajouter ou retirer des crédits à un compte, avec un motif (en-tête Idempotency-Key obligatoire)")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}