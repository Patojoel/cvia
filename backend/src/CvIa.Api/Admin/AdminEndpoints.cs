using CvIa.Api.Shared.Authentication;
using CvIa.Api.Shared.RateLimiting;

namespace CvIa.Api.Admin;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdmin(this IEndpointRouteBuilder api)
    {
        var admin = api.MapAdminGroup();
        admin.MapAdminJournal();
        admin.MapAdminAccounts();
        admin.MapAdminCredits();
        admin.MapAdminCountries();
        admin.MapAdminStatistics();
        admin.MapAdminPrompts();
        admin.MapAdminJobCatalog();

        // Sans elle, le 405 ou le 415 du routage passerait avant la politique Admin et dirait que la route existe (UC-072 RC1).
        // « Map » sans liste de méthodes : une méthode inhabituelle (PROPFIND) ne doit pas plus en dire.
        admin.Map("/{**path}", () => TypedResults.NotFound()).ExcludeFromDescription();
        return api;
    }

    /// <summary>Le groupe <c>/admin</c> : toute route d'administration s'y ajoute et hérite de la politique et de la limite.</summary>
    public static RouteGroupBuilder MapAdminGroup(this IEndpointRouteBuilder api) =>
        api.MapGroup("/admin")
            .RequireAuthorization(AdminAccess.PolicyName)
            .RequireRateLimiting(RateLimitPolicies.AdminPerUser)
            .WithTags("Admin");
}