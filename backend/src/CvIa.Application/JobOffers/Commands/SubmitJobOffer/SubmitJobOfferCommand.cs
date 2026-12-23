using CvIa.Application.Shared;

namespace CvIa.Application.JobOffers.Commands.SubmitJobOffer;

/// <summary>
/// UC-050 et UC-051 : donner une offre par son texte (<paramref name="Text"/>) ou son image (<paramref name="Image"/>), à lire en tâche de
/// fond, gratuitement. <paramref name="OfferId"/> vient du front. Le type de l'image se lit sur son contenu.
/// </summary>
public sealed record SubmitJobOfferCommand(Guid UserId, Guid OfferId, string? Text, byte[]? Image)
    : ICommand<SubmitJobOfferResponse>;