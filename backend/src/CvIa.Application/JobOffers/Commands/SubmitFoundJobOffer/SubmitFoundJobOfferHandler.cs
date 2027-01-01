using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.JobOffers.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;

namespace CvIa.Application.JobOffers.Commands.SubmitFoundJobOffer;

/// <summary>Comme UC-050 : même limite du jour (R6), même lecture gratuite. Une offre déjà ouverte est rendue telle quelle.</summary>
public sealed class SubmitFoundJobOfferHandler(IJobOfferRepository offers, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<SubmitFoundJobOfferCommand, SubmitJobOfferResponse>
{
    public async Task<SubmitJobOfferResponse> Handle(SubmitFoundJobOfferCommand command, CancellationToken cancellationToken)
    {
        await offers.LockAccount(command.UserId, cancellationToken);
        if (await offers.FindOfOwner(command.UserId, command.OfferId, cancellationToken) is { } existing)
        {
            return new SubmitJobOfferResponse(existing.Id, existing.JobId);
        }

        var now = clock.GetUtcNow();
        JobOfferRules.CheckDailyLimit(await offers.CountSince(command.UserId, now - JobOfferRules.DailyWindow, cancellationToken));
        if (command.Sheet is { } sheet)
        {
            var ready = JobOffer.Submit(command.OfferId, command.UserId, JobOfferSource.Search, jobId: null, now, sheet);
            ready.Fill(sheet with { AskedSites = CvLinkSites.AskedByAnnouncement(command.Text) });
            await offers.Save(ready, cancellationToken);
            return new SubmitJobOfferResponse(ready.Id, ready.JobId);
        }

        var input = new JobOfferReadInput(command.OfferId, JobOfferRules.CheckText(command.Text), Image: null, ImageContentType: null)
        {
            PageUrl = JobOfferLinks.Normalize(command.PageUrl),
        };
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.OfferRead,
                Credits: 0,
                $"offer:{command.OfferId}",
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, JobOfferReadInput.Json))),
            cancellationToken);
        var offer = JobOffer.Submit(command.OfferId, command.UserId, JobOfferSource.Search, job.JobId, now);
        await offers.Save(offer, cancellationToken);
        return new SubmitJobOfferResponse(offer.Id, offer.JobId);
    }
}