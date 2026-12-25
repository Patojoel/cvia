using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Commands.RequestJobSearch;

/// <summary>
/// UC-096 : chercher des offres pour 2 crédits, à partir du CV global ou du CV adapté <paramref name="TailoredCvId"/>.
/// <paramref name="SearchId"/> vient du front ; <paramref name="Town"/> vide = tout le pays du compte.
/// </summary>
public sealed record RequestJobSearchCommand(
    Guid UserId, Guid SearchId, string IdempotencyKey, string Job, string Town, string Language, Guid? TailoredCvId)
    : ICommand<RequestJobSearchResponse>;