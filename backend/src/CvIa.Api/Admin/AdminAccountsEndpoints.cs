using CvIa.Api.Admin.Mappers;
using CvIa.Api.Admin.Requests;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Admin.Commands.OpenSupportAccountView;
using CvIa.Application.Admin.Queries.SearchAccounts;
using CvIa.Application.Shared;

namespace CvIa.Api.Admin;

/// <summary>UC-074 et UC-075 : retrouver un compte et voir sa fiche de support.</summary>
internal static class AdminAccountsEndpoints
{
    public static void MapAdminAccounts(this RouteGroupBuilder admin)
    {
        // POST : le numéro et l'e-mail ne passent jamais dans une URL, donc dans aucun journal d'accès.
        admin.MapPost("/accounts/search", (SearchAccountsRequest body, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(SearchAccountsMapper.ToQuery(body), ct))
            .WithMetadata(new AdminSearchRoute())
            .WithName("SearchAccounts")
            .WithSummary("Retrouver un compte par son numéro complet, son e-mail ou son identifiant")
            .Produces<AccountSearchReadModel>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // POST : ouvrir la fiche l'inscrit au journal (UC-073 R4).
        admin.MapPost("/accounts/{userId:guid}/views", (Guid userId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(OpenSupportAccountViewMapper.ToCommand(userId, user), ct))
            .WithName("OpenSupportAccountView")
            .WithSummary("Ouvrir la fiche de support d'un compte (inscrit au journal)")
            .Produces<OpenSupportAccountViewResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}