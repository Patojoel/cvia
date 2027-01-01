using CvIa.Application.JobSearches.Commands.CountJobSearch;
using CvIa.Application.JobSearches.Commands.ObtainOffers;
using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;

namespace CvIa.Api.JobSearches;

/// <summary>Requête HTTP et compte du jeton vers commande : renomme et assemble, sans règle.</summary>
internal static class JobSearchMappers
{
    public static ObtainOffersCommand ToCommand(RequestJobSearchRequest body, string idempotencyKey, ICurrentUser user) => new(
        user.UserId,
        body.Id,
        idempotencyKey,
        new JobSearchQuery(body.Job, body.Town, body.CountryCode, body.Language, body.TailoredCvId)
        {
            Offers = body.Offers,
            IsRemote = body.IsRemote,
            From = body.From,
            To = body.To,
        },
        body.IsElsewhere);

    public static CountJobSearchCommand ToCommand(CountJobSearchRequest body, ICurrentUser user) => new(
        user.UserId,
        new JobSearchQuery(body.Job, body.Town, body.CountryCode, "fr", null) { IsRemote = body.IsRemote, From = body.From, To = body.To });
}