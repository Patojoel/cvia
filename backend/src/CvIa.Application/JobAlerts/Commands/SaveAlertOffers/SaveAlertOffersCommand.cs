using CvIa.Application.Shared;
using CvIa.Domain.JobAlerts;

namespace CvIa.Application.JobAlerts.Commands.SaveAlertOffers;

/// <summary>UC-103 : les annonces du jour comparées au CV, toutes du même compte.</summary>
public sealed record SaveAlertOffersCommand(Guid UserId, IReadOnlyList<JobAlertOffer> Offers) : ICommand<SaveAlertOffersResponse>;