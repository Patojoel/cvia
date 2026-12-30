using CvIa.Application.JobSearches.Commands.RequestJobSearch;
using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;

namespace CvIa.Api.JobSearches;

/// <summary>Requête HTTP et compte du jeton vers commande : renomme et assemble, sans règle.</summary>
internal static class JobSearchMappers
{
    public static RequestJobSearchCommand ToCommand(RequestJobSearchRequest body, string idempotencyKey, ICurrentUser user) => new(
        user.UserId,
        body.Id,
        idempotencyKey,
        new JobSearchQuery(body.Job, body.Town, body.CountryCode, body.Language, body.TailoredCvId)
        {
            Offers = body.Offers,
            IsRemote = body.IsRemote,
            From = body.From,
            To = body.To,
        });
}