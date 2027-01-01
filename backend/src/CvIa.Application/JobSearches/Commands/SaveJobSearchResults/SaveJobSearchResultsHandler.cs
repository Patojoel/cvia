using System.Text.Json;

using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.JobSearches.Jobs;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobSearches.Commands.SaveJobSearchResults;

/// <summary>
/// Les offres, les annonces obtenues, la fin de la tâche et la demande de tri dans une transaction. Seules les annonces que le compte n'a pas
/// encore sont données (UC-121 R12), et débitées au prix du total moins ce qui est déjà payé (R8). Une tâche terminée n'écrit rien.
/// </summary>
public sealed class SaveJobSearchResultsHandler(
    IJobSearchRepository searches,
    IAiJobRepository jobs,
    IObtainedPostingRepository obtained,
    IJobSearchCvReader cvs,
    ICommandDispatcher commands,
    IIdGenerator ids,
    TimeProvider clock)
    : ICommandHandler<SaveJobSearchResultsCommand, SaveJobSearchResultsResponse>
{
    public async Task<SaveJobSearchResultsResponse> Handle(SaveJobSearchResultsCommand command, CancellationToken cancellationToken)
    {
        // Un achat du même compte en même temps : la même annonce ne serait pas payée deux fois.
        await searches.LockAccount(command.UserId, cancellationToken);
        var search = await searches.FindOfOwner(command.UserId, command.SearchId, cancellationToken) ?? throw new JobSearchNotFound();
        var job = await jobs.Find(command.UserId, command.JobId, cancellationToken) ?? throw new AiJobNotFound();
        if (job.Status != AiJobStatus.Pending)
        {
            return new SaveJobSearchResultsResponse(search.Id, 0);
        }

        // Vide quand la recherche est partie directement chez le fournisseur.
        var given = await searches.ListResults(command.UserId, search.Id, cancellationToken);
        var tasks = await searches.ListTasks(command.UserId, search.Id, cancellationToken);
        var wanted = tasks.Any(task => task.JobId == job.Id && task.Purpose == JobSearchPurposes.Complete)
            ? JobSearchRules.ElsewhereFor(given.Count).Offers
            : search.Query.Offers;
        var found = command.Postings
            .Select(posting => new Found(
                posting,
                JobPostings.Fingerprints(posting, search.Query.CountryCode),
                JobPostings.CopyMarks(posting, search.Query.CountryCode)))
            .ToList();
        var mine = await obtained.Find(command.UserId, [.. found.SelectMany(offer => offer.KnownBy).Distinct()], cancellationToken);
        var chosen = New(found, [.. mine]).Take(wanted).ToList();
        if (chosen.Count == 0)
        {
            throw new NoJobFound();
        }

        var price = JobSearchRules.PriceOf(given.Count + chosen.Count) - JobSearchRules.PriceOf(given.Count);
        await commands.Send(new CompleteAiJobCommand(command.UserId, job.Id, price), cancellationToken);
        await searches.AddResults(
            search, [.. chosen.Select(offer => new JobSearchResult(ids.NewId(), offer.Posting, Fit: null))], cancellationToken);
        var now = clock.GetUtcNow();
        List<ObtainedPosting> kept = [.. chosen.SelectMany(offer => offer.Prints).Select(print => new ObtainedPosting(command.UserId, print, now))];
        if (await obtained.AddMissing(kept, cancellationToken) != kept.Count)
        {
            throw new ConcurrencyConflictError();
        }

        await obtained.AddMissing(ObtainedPosting.MarksOf(command.UserId, chosen.SelectMany(offer => offer.Copies), now), cancellationToken);
        await Rank(search, job.Id, now, cancellationToken);
        return new SaveJobSearchResultsResponse(search.Id, chosen.Count);
    }

    // R12 : ni obtenue par l'une de ses empreintes, ni copie, à la ville près, d'une offre déjà obtenue ou prise dans cette liste.
    private static IEnumerable<Found> New(IEnumerable<Found> found, HashSet<string> mine)
    {
        foreach (var offer in found)
        {
            if (offer.KnownBy.Any(mine.Contains))
            {
                continue;
            }

            mine.UnionWith(offer.Prints);
            mine.UnionWith(offer.Copies.Select(copy => copy.Held));
            yield return offer;
        }
    }

    private sealed record Found(JobPosting Posting, IReadOnlyList<string> Prints, IReadOnlyList<PostingCopyMarks> Copies)
    {
        public IEnumerable<string> KnownBy => Prints.Concat(Copies.SelectMany(copy => copy.Blocking));
    }

    // UC-121 R6 : gratuit, à part : une panne de l'assistant ne perd pas une recherche déjà payée au fournisseur.
    private async Task Rank(JobSearch search, Guid searchJobId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // Le CV vient d'être supprimé : les offres restent, par date.
        if (await cvs.Find(search.UserId, search.Query.TailoredCvId, cancellationToken) is null)
        {
            return;
        }

        var rank = await commands.Send(
            new RequestAiJobCommand(
                search.UserId,
                AiJobKinds.OffersRank,
                Credits: 0,
                // « : » n'est pas permis dans la clé d'un candidat : la sienne ne peut pas prendre celle-ci.
                $"rank:{searchJobId}",
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(new JobSearchInput(search.Id), JobSearchInput.Json))),
            cancellationToken);
        await searches.AddTask(
            new JobSearchTask(rank.JobId, search.UserId, search.Id, JobSearchPurposes.Rank, now), cancellationToken);
    }
}