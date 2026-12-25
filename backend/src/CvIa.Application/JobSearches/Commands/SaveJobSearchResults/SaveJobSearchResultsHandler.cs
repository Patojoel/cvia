using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Application.JobSearches.Commands.SaveJobSearchResults;

/// <summary>
/// Les offres et la fin de la tâche (débit) dans une transaction. Une tâche déjà terminée n'écrit rien : la recherche garde ses premières offres.
/// </summary>
public sealed class SaveJobSearchResultsHandler(IJobSearchRepository searches, ICommandDispatcher commands, IIdGenerator ids)
    : ICommandHandler<SaveJobSearchResultsCommand, SaveJobSearchResultsResponse>
{
    public async Task<SaveJobSearchResultsResponse> Handle(SaveJobSearchResultsCommand command, CancellationToken cancellationToken)
    {
        var search = await searches.FindOfOwner(command.UserId, command.SearchId, cancellationToken) ?? throw new JobSearchNotFound();
        if ((await commands.Send(new CompleteAiJobCommand(command.UserId, search.JobId), cancellationToken)).IsCompleted)
        {
            var results = command.Offers.Select(offer => new JobSearchResult(ids.NewId(), offer.Posting, offer.Fit)).ToList();
            await searches.AddResults(search, results, cancellationToken);
        }

        return new SaveJobSearchResultsResponse(search.Id, command.Offers.Count);
    }
}