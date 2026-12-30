using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Commands.RequestJobSearch;

/// <summary>
/// UC-096, UC-112 : chercher des offres, à partir du CV global ou du CV adapté de <paramref name="Query"/>. Le prix va avec le nombre d'offres
/// demandé ; <paramref name="SearchId"/> vient du front.
/// </summary>
public sealed record RequestJobSearchCommand(Guid UserId, Guid SearchId, string IdempotencyKey, JobSearchQuery Query)
    : ICommand<RequestJobSearchResponse>;