using CvIa.Application.Shared;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers.Commands.CorrectJobOfferSheet;

/// <summary>UC-053 : le candidat corrige la fiche de son offre, gratuitement (R2). <paramref name="Version"/> : celle qu'il a lue.</summary>
public sealed record CorrectJobOfferSheetCommand(Guid UserId, Guid OfferId, int Version, JobOfferSheet Sheet) : ICommand<CorrectJobOfferSheetResponse>;