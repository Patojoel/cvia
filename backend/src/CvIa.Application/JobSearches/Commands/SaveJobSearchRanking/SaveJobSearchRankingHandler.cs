using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Application.JobSearches.Commands.SaveJobSearchRanking;

/// <summary>Une tâche déjà terminée n'écrit rien. Le tri est gratuit : aucun crédit ne bouge.</summary>
public sealed class SaveJobSearchRankingHandler(IJobSearchRepository searches, IJobSearchCvReader cvs, ICommandDispatcher commands)
    : ICommandHandler<SaveJobSearchRankingCommand, SaveJobSearchRankingResponse>
{
    public async Task<SaveJobSearchRankingResponse> Handle(SaveJobSearchRankingCommand command, CancellationToken cancellationToken)
    {
        var done = await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken);
        if (done.IsCompleted)
        {
            var search = await searches.FindOfOwner(command.UserId, command.SearchId, cancellationToken) ?? throw new JobSearchNotFound();
            // UC-037 : le CV supprimé pendant que l'assistant triait, les raisons qui le citent ne s'écrivent pas.
            var fits = await cvs.Find(command.UserId, search.Query.TailoredCvId, cancellationToken) is null
                ? [.. command.Fits.Select(fit => (fit.ResultId, fit.Fit with { Reason = "" }))]
                : command.Fits;
            await searches.SetFits(command.UserId, command.SearchId, fits, cancellationToken);
        }

        return new SaveJobSearchRankingResponse(command.SearchId, done.IsCompleted);
    }
}