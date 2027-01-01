using CvIa.Application.Shared;

namespace CvIa.Application.JobSearches.Commands.RequestElsewhereSearch;

/// <summary>UC-121 R8 : chercher ailleurs ce qui manque à une recherche prise dans notre base.</summary>
public sealed record RequestElsewhereSearchCommand(Guid UserId, Guid SearchId, string IdempotencyKey)
    : ICommand<RequestElsewhereSearchResponse>, IRetriedOnConcurrencyConflict;