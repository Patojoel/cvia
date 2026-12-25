using CvIa.Api.Admin.Mappers;
using CvIa.Api.Admin.Requests;
using CvIa.Application.Admin.Queries.ListPrompts;
using CvIa.Application.Shared;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CvIa.Api.Admin;

/// <summary>UC-084 : la version utilisée de chaque consigne. Aucun texte de consigne ne se lit ni ne s'écrit ici (R2).</summary>
internal static class AdminPromptsEndpoints
{
    public static void MapAdminPrompts(this RouteGroupBuilder admin)
    {
        admin.MapGet("/prompts", async Task<Ok<PromptsReadModel>> (IQueryDispatcher queries, CancellationToken ct) =>
                TypedResults.Ok(await queries.Send(new ListPromptsQuery(), ct)))
            .WithName("ListPrompts")
            .WithSummary("Les consignes, leurs versions livrées et leurs appels des 30 derniers jours")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        admin.MapPut("/prompts/{prompt}/active-version", async Task<NoContent> (
                string prompt, ActivatePromptVersionRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(ActivatePromptVersionMapper.ToCommand(prompt, body, user), ct);
                return TypedResults.NoContent();
            })
            .WithName("ActivatePromptVersion")
            .WithSummary("Choisir la version utilisée d'une consigne")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}