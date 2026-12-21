using CvIa.Application.Billing.Queries.GetMyCredits;
using CvIa.Application.Shared;

namespace CvIa.Api.Billing;

public static class BillingEndpoints
{
    public static IEndpointRouteBuilder MapBilling(this IEndpointRouteBuilder api)
    {
        // UC-021 : le compte est celui du jeton (R8) ; un compte sans mouvement lit 0 et une liste vide, jamais 404.
        api.MapGet("/me/credits", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMyCreditsQuery(user.UserId), ct))
            .RequireAuthorization()
            .WithTags("Credits")
            .WithName("GetMyCredits")
            .WithSummary("Lire le solde et les derniers mouvements de crédits de l'utilisateur connecté")
            .Produces<MyCreditsReadModel>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return api;
    }
}