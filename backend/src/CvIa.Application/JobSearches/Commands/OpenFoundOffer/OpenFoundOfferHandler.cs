using CvIa.Application.JobOffers.Commands.SubmitFoundJobOffer;
using CvIa.Application.JobOffers.Commands.SubmitJobOffer;
using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Application.JobSearches.Commands.OpenFoundOffer;

/// <summary>
/// UC-096 R8 : le texte de l'annonce, déjà en base, part à la lecture d'offre (UC-050), sauf si la fiche est déjà là (UC-121 R7). La page de
/// l'annonce n'est jamais ouverte.
/// </summary>
public sealed class OpenFoundOfferHandler(IJobSearchRepository searches, ICommandDispatcher commands)
    : ICommandHandler<OpenFoundOfferCommand, SubmitJobOfferResponse>
{
    public async Task<SubmitJobOfferResponse> Handle(OpenFoundOfferCommand command, CancellationToken cancellationToken)
    {
        var result = await searches.FindResult(command.UserId, command.SearchId, command.ResultId, cancellationToken) ?? throw new JobSearchNotFound();
        return await commands.Send(
            new SubmitFoundJobOfferCommand(command.UserId, result.Id, result.Posting.ToOfferText(), result.Posting.Url, result.Posting.Sheet), cancellationToken);
    }
}