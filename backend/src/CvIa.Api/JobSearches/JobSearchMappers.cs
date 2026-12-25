using CvIa.Application.JobSearches.Commands.RequestJobSearch;
using CvIa.Application.Shared;

namespace CvIa.Api.JobSearches;

/// <summary>Requête HTTP et compte du jeton vers commande : renomme et assemble, sans règle.</summary>
internal static class JobSearchMappers
{
    public static RequestJobSearchCommand ToCommand(RequestJobSearchRequest body, string idempotencyKey, ICurrentUser user) =>
        new(user.UserId, body.Id, idempotencyKey, body.Job, body.Town, body.Language, body.TailoredCvId);
}