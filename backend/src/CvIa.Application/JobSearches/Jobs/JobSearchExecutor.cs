using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.JobSearches.Commands.SaveJobSearchResults;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobSearches.Jobs;

/// <summary>
/// UC-096, UC-121 R8 : cherche les annonces chez le fournisseur, les trie (R5) et les enregistre (débit). Rien de nouveau : échec sans
/// nouvelle tentative, crédits rendus (R3). Aucun appel à l'assistant ici : le tri selon le CV est une tâche à part (UC-121 R6).
/// </summary>
public sealed class JobSearchExecutor(
    IJobSearchRepository searches,
    IJobSearchProvider provider,
    IProviderBudgetRefresh budget,
    ICommandDispatcher commands,
    TimeProvider clock) : IAiJobExecutor
{
    private const int SaveAttempts = 3;

    public string Kind => AiJobKinds.OffersSearch;

    /// <summary>Le fournisseur a pu facturer un essai raté : on ne le rappelle pas.</summary>
    public int Attempts => 1;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<JobSearchInput>(input.Content, JobSearchInput.Json) ?? throw new AiOutputRejected();
        var search = await searches.FindOfOwner(job.UserId, request.SearchId, cancellationToken) ?? throw new JobSearchNotFound();
        var query = search.Query;
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var tasks = await searches.ListTasks(job.UserId, search.Id, cancellationToken);
        if (tasks.Any(task => task.JobId == job.Id && task.Purpose == JobSearchPurposes.Complete))
        {
            // Le total visé, pas seulement ce qui manque : le fournisseur rend aussi des annonces que le compte a déjà.
            var given = (await searches.ListResults(job.UserId, search.Id, cancellationToken)).Count;
            var oldest = today.AddDays(-JobSearchRules.MaxPeriodDays);
            query = query with
            {
                Offers = given + JobSearchRules.ElsewhereFor(given).Offers,
                // UC-112 R6 : la période choisie à l'époque a vieilli avec la recherche.
                From = query.From < oldest ? oldest : query.From,
            };
        }

        var found = await Find(query, cancellationToken);
        // Tout ce qui est bon : celles déjà obtenues s'écartent à l'enregistrement, qui garde le nombre voulu.
        var postings = JobPostings.Keep(
            found, query with { Offers = int.MaxValue }, today, await searches.KnownUrls(job.UserId, cancellationToken));
        if (postings.Count == 0)
        {
            throw new NoJobFound();
        }

        await Save(new SaveJobSearchResultsCommand(job.UserId, job.Id, search.Id, postings), cancellationToken);
    }

    // Les annonces sont là et payées au fournisseur : seul l'enregistrement se réessaie, jamais la recherche.
    private async Task Save(SaveJobSearchResultsCommand command, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await commands.Send(command, cancellationToken);
                return;
            }
            catch (Exception error) when (attempt < SaveAttempts
                && !cancellationToken.IsCancellationRequested
                && error is not (BusinessRuleViolation or NotFoundError))
            {
            }
        }
    }

    // La dépense se relit après chaque recherche, même en échec : le fournisseur a pu la facturer.
    private async Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken)
    {
        try
        {
            return await provider.Find(query, cancellationToken);
        }
        finally
        {
            await budget.Refresh(cancellationToken);
        }
    }
}