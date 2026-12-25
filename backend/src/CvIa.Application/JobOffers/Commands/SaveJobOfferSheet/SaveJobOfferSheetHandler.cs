using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Application.JobOffers.Commands.SaveJobOfferSheet;

/// <summary>
/// Remplit la fiche de l'offre et termine la tâche, dans une transaction. Une fiche hors bornes est refusée (R7). Un lien lu devient une
/// lecture partagée (UC-052 R5), avec la fiche telle que lue (jamais une correction d'un candidat).
/// </summary>
public sealed class SaveJobOfferSheetHandler(
    IJobOfferRepository offers, IJobOfferLinkReadingRepository readings, ICommandDispatcher commands, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<SaveJobOfferSheetCommand, SaveJobOfferSheetResponse>
{
    public async Task<SaveJobOfferSheetResponse> Handle(SaveJobOfferSheetCommand command, CancellationToken cancellationToken)
    {
        var offer = await offers.FindOfOwner(command.UserId, command.OfferId, cancellationToken) ?? throw new JobOfferNotFound();
        offer.Fill(command.Sheet);
        await offers.Save(offer, cancellationToken);
        if (command.Url is { } url)
        {
            // Retrouvée par le lien donné, mais rangée sous l'adresse de la vraie page : une redirection ne se fait pas passer pour un site d'emploi.
            await readings.Put(
                new JobOfferLinkReading(ids.NewId(), JobOfferLinks.Hash(url), command.PageUrl ?? url, offer.Sheet!, clock.GetUtcNow()), cancellationToken);
        }

        await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken);
        return new SaveJobOfferSheetResponse(offer.Id);
    }
}