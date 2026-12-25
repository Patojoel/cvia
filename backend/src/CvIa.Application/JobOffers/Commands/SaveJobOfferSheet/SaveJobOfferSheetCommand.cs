using CvIa.Application.Shared;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers.Commands.SaveJobOfferSheet;

/// <summary>
/// UC-050 à UC-052 : résultat de la tâche <c>offer.read</c>, envoyé par son exécuteur. <paramref name="Url"/> : le lien lu, à partager (R5) ;
/// <paramref name="PageUrl"/> : la page où il a mené.
/// </summary>
public sealed record SaveJobOfferSheetCommand(Guid UserId, Guid OfferId, Guid JobId, JobOfferSheet Sheet, string? Url = null, string? PageUrl = null) : ICommand<SaveJobOfferSheetResponse>;