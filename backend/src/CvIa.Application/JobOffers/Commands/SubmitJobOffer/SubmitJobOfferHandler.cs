using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.JobOffers.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers.Commands.SubmitJobOffer;

/// <summary>
/// UC-050 et UC-051 : vérifie le texte ou l'image (R2, R3) et la limite du jour (R6), puis demande la tâche <c>offer.read</c>, gratuite
/// (aucune réservation), et enregistre l'offre en lecture. Le même id renvoyé de nouveau rend la même offre (renvoi automatique du front).
/// </summary>
public sealed class SubmitJobOfferHandler(IJobOfferRepository offers, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<SubmitJobOfferCommand, SubmitJobOfferResponse>
{
    public async Task<SubmitJobOfferResponse> Handle(SubmitJobOfferCommand command, CancellationToken cancellationToken)
    {
        await offers.LockAccount(command.UserId, cancellationToken);
        if (await offers.FindOfOwner(command.UserId, command.OfferId, cancellationToken) is { } existing)
        {
            return new SubmitJobOfferResponse(existing.Id, existing.JobId);
        }

        var input = command.Image is { } image
            ? new JobOfferReadInput(command.OfferId, null, image, JobOfferRules.ImageType(image))
            : new JobOfferReadInput(command.OfferId, JobOfferRules.CheckText(command.Text ?? ""), null, null);
        var now = clock.GetUtcNow();
        JobOfferRules.CheckDailyLimit(await offers.CountSince(command.UserId, now - JobOfferRules.DailyWindow, cancellationToken));

        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.OfferRead,
                Credits: 0,
                $"offer:{command.OfferId}",
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, JobOfferReadInput.Json))),
            cancellationToken);
        var source = command.Image is null ? JobOfferSource.Text : JobOfferSource.Image;
        var offer = JobOffer.Submit(command.OfferId, command.UserId, source, job.JobId, now);
        await offers.Save(offer, cancellationToken);
        return new SubmitJobOfferResponse(offer.Id, offer.JobId);
    }
}