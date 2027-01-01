using CvIa.Application.JobSearches.Commands.ObtainOffers;
using CvIa.Application.Shared;

namespace CvIa.Application.JobAlerts.Commands.ObtainAlertOffers;

/// <summary>UC-121 A3 : acheter les autres offres de la nuit d'une alerte. <paramref name="SearchId"/> vient du front.</summary>
public sealed record ObtainAlertOffersCommand(Guid UserId, Guid AlertId, Guid SearchId, string IdempotencyKey, int Offers)
    : ICommand<ObtainOffersResponse>, IRetriedOnConcurrencyConflict;