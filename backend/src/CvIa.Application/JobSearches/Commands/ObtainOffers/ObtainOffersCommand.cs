using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Commands.ObtainOffers;

/// <summary>
/// UC-121 : la seule porte d'une demande d'offres. Pays prêt : les offres sont prises dans notre base et débitées. Pays pas prêt, ou
/// <paramref name="IsElsewhere"/> : la recherche chez le fournisseur. <paramref name="SearchId"/> vient du front.
/// </summary>
public sealed record ObtainOffersCommand(Guid UserId, Guid SearchId, string IdempotencyKey, JobSearchQuery Query, bool IsElsewhere)
    : ICommand<ObtainOffersResponse>, IRetriedOnConcurrencyConflict
{
    /// <summary>UC-121 A3 : les annonces d'une alerte. Seules celles-ci se prennent, et jamais chez le fournisseur.</summary>
    public IReadOnlyList<Guid>? OnlyPostings { get; init; }
}