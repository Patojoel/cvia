using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.Shared;

namespace CvIa.Application.JobAlerts.Commands.OpenAlertOffer;

/// <summary>UC-103 R6 : faire d'une offre reçue une offre du candidat, gratuitement, pour adapter son CV.</summary>
public sealed record OpenAlertOfferCommand(Guid UserId, Guid AlertOfferId) : ICommand<SubmitJobOfferResponse>;