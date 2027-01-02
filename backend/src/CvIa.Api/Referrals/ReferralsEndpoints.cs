using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Referrals.Queries.GetMyReferral;
using CvIa.Application.Shared;

namespace CvIa.Api.Referrals;

/// <summary>UC-105 : son code de parrainage et ses filleuls. Le code donné à l'inscription passe par la connexion (UC-003, UC-004).</summary>
public static class ReferralsEndpoints
{
    public static IEndpointRouteBuilder MapReferrals(this IEndpointRouteBuilder api)
    {
        api.MapGet("/me/referral", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) => queries.Send(new GetMyReferralQuery(user.UserId), ct))
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.MyHistoriesPerUser)
            .WithTags("Referrals")
            .WithName("GetMyReferral")
            .WithSummary("Lire son code de parrainage, ses filleuls (sans nom ni numéro) et les crédits reçus")
            .Produces<MyReferralReadModel>()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return api;
    }
}