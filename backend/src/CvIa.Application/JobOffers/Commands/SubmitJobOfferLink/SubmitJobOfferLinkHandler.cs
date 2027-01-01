using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.JobOffers.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers.Commands.SubmitJobOfferLink;

/// <summary>
/// UC-052 : normalise l'adresse (R4 : http ou https, port par défaut, sans identifiants), compte la limite du jour (R6), puis réutilise la
/// lecture partagée encore fraîche (R5 : offre prête, aucune tâche) ou demande la tâche <c>offer.read</c> qui récupérera la page.
/// </summary>
public sealed class SubmitJobOfferLinkHandler(
    IJobOfferRepository offers, IJobOfferLinkReadingRepository readings, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<SubmitJobOfferLinkCommand, SubmitJobOfferResponse>
{
    public async Task<SubmitJobOfferResponse> Handle(SubmitJobOfferLinkCommand command, CancellationToken cancellationToken)
    {
        await offers.LockAccount(command.UserId, cancellationToken);
        if (await offers.FindOfOwner(command.UserId, command.OfferId, cancellationToken) is { } existing)
        {
            return new SubmitJobOfferResponse(existing.Id, existing.JobId);
        }

        var url = JobOfferLinks.Normalize(command.Url);
        var now = clock.GetUtcNow();
        JobOfferRules.CheckDailyLimit(await offers.CountSince(command.UserId, now - JobOfferRules.DailyWindow, cancellationToken));

        if (await readings.Find(JobOfferLinks.Hash(url), cancellationToken) is { } reading && reading.IsFresh(now))
        {
            var sheet = reading.Sheet with { Contact = (reading.Sheet.Contact ?? JobOfferContact.None) with { Url = url } };
            var reused = JobOffer.Submit(command.OfferId, command.UserId, JobOfferSource.Link, jobId: null, now, sheet);
            await offers.Save(reused, cancellationToken);
            return new SubmitJobOfferResponse(reused.Id, JobId: null);
        }

        var input = new JobOfferReadInput(command.OfferId, Text: null, Image: null, ImageContentType: null, url);
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.OfferRead,
                Credits: 0,
                $"offer:{command.OfferId}",
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, JobOfferReadInput.Json))),
            cancellationToken);
        var offer = JobOffer.Submit(command.OfferId, command.UserId, JobOfferSource.Link, job.JobId, now);
        await offers.Save(offer, cancellationToken);
        return new SubmitJobOfferResponse(offer.Id, offer.JobId);
    }
}