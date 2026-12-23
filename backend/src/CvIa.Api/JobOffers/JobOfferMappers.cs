using CvIa.Application.JobOffers.Commands.CorrectJobOfferSheet;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.JobOffers.Commands.SubmitJobOfferLink;
using CvIa.Application.Shared;
using CvIa.Domain.JobOffers;

namespace CvIa.Api.JobOffers;

/// <summary>Requête HTTP et compte du jeton vers commande : renomme et assemble, sans règle.</summary>
internal static class JobOfferMappers
{
    public static SubmitJobOfferCommand ToCommand(SubmitJobOfferTextRequest body, ICurrentUser user) =>
        new(user.UserId, body.Id, body.Text, Image: null);

    public static SubmitJobOfferCommand ToCommand(Guid offerId, byte[] image, ICurrentUser user) =>
        new(user.UserId, offerId, Text: null, image);

    public static SubmitJobOfferLinkCommand ToCommand(SubmitJobOfferLinkRequest body, ICurrentUser user) =>
        new(user.UserId, body.Id, body.Url);

    public static CorrectJobOfferSheetCommand ToCommand(Guid offerId, CorrectJobOfferSheetRequest body, ICurrentUser user) =>
        new(user.UserId, offerId, body.Version, new JobOfferSheet(
            body.Title, body.Company, body.Location, body.ContractType, body.Missions, body.Skills, body.Education, body.Experience,
            body.Language, body.Deadline));
}