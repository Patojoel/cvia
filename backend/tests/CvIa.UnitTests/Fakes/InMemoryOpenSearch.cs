using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;

namespace CvIa.UnitTests.Fakes;

/// <summary>Le nombre rendu dépend des conditions demandées, que le test lit ensuite.</summary>
internal sealed class InMemoryOpenPostings(params string[] ready) : IOpenPostings
{
    public Func<OpenPostingsCriteria, OpenPostingsTotals> Totals { get; set; } = _ => new OpenPostingsTotals(0, 0);

    public List<OpenPostingsCriteria> Counted { get; } = [];

    public Task<IReadOnlyList<string>> ReadyCountries(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<string>>(ready);

    public Task<OpenPostingsTotals> Count(Guid userId, OpenPostingsCriteria criteria, CancellationToken cancellationToken)
    {
        Counted.Add(criteria);
        return Task.FromResult(Totals(criteria));
    }

    public List<OpenPosting> Available { get; } = [];

    public Task<IReadOnlyList<OpenPosting>> List(
        Guid userId, OpenPostingsCriteria criteria, int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<OpenPosting>>(
            [.. Available.Where(p => criteria.Only is null || criteria.Only.Contains(p.Id)).Take(take)]);

    public async Task<IReadOnlyList<Guid>> Ids(
        Guid userId, OpenPostingsCriteria criteria, int take, CancellationToken cancellationToken) =>
        [.. (await List(userId, criteria, take, cancellationToken)).Select(p => p.Id)];
}

internal sealed class FixedTradeNames(params (string Name, string Code)[] names) : ITradeNames
{
    public Task<IReadOnlyDictionary<string, KnownTradeName>> Find(IReadOnlyCollection<string> keys, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, KnownTradeName>>(names
            .Where(n => keys.Contains(n.Name))
            .GroupBy(n => n.Name)
            .ToDictionary(g => g.Key, g => new KnownTradeName([.. g.Select(n => n.Code)])));
}

/// <summary>Comme la base : une fois par jour la même recherche, et dix lignes au plus par compte et par jour.</summary>
internal sealed class InMemoryEmptySearches : IEmptySearchRepository
{
    public List<(Guid UserId, EmptySearch Search, DateOnly Day)> Rows { get; } = [];

    public Task Record(Guid id, Guid userId, EmptySearch search, DateOnly day, CancellationToken cancellationToken)
    {
        if (!Rows.Contains((userId, search, day)) && Rows.Count(r => r.UserId == userId && r.Day == day) < EmptySearch.MaxPerDay)
        {
            Rows.Add((userId, search, day));
        }

        return Task.CompletedTask;
    }
}

internal sealed class InMemoryObtainedPostings : IObtainedPostingRepository
{
    public List<ObtainedPosting> Rows { get; } = [];

    /// <summary>Une ligne par offre, sans les marques qui reconnaissent une copie.</summary>
    public IEnumerable<ObtainedPosting> Offers => Rows.Where(r => !r.Fingerprint.StartsWith(PostingCopyMarks.Prefix, StringComparison.Ordinal));

    public Task<int> AddMissing(IReadOnlyList<ObtainedPosting> postings, CancellationToken cancellationToken)
    {
        var added = postings.Where(p => !Rows.Exists(r => r.UserId == p.UserId && r.Fingerprint == p.Fingerprint)).ToList();
        Rows.AddRange(added);
        return Task.FromResult(added.Count);
    }

    public Task<bool> HasAny(Guid userId, CancellationToken cancellationToken) => Task.FromResult(Rows.Exists(r => r.UserId == userId));

    public Task<IReadOnlyList<string>> Find(Guid userId, IReadOnlyList<string> fingerprints, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<string>>(
            [.. Rows.Where(r => r.UserId == userId && fingerprints.Contains(r.Fingerprint)).Select(r => r.Fingerprint)]);
}