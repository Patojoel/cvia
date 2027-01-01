using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobAlerts.Commands.GiveAlertOffers;

public sealed record AlertCandidate(
    Guid AlertId, JobPosting Posting, IReadOnlyList<string> Fingerprints, PostingCopyMarks? Copies, string Level)
{
    /// <summary>UC-121 R12 : ce qui, déjà gardé par le compte, dit qu'il a cette offre.</summary>
    public IEnumerable<string> KnownBy => Fingerprints.Concat(Copies?.Blocking ?? []);
}

/// <summary>UC-121 A3 : donner les offres gratuites du jour, la meilleure d'abord. Envoyée par le tour du jour, jamais par une route.</summary>
public sealed record GiveAlertOffersCommand(Guid UserId, IReadOnlyList<AlertCandidate> Candidates)
    : ICommand<GiveAlertOffersResponse>, IRetriedOnConcurrencyConflict;