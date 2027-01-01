using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.UnitTests.Fakes;

/// <summary>Comme la base : un site n'est qu'une fois par pays.</summary>
public sealed class InMemoryJobCatalog : IPreparedCountryRepository, IJobSourceRepository
{
    private readonly Dictionary<string, PreparedCountry> _countries = [];

    public List<JobSource> Sources { get; } = [];

    public IEnumerable<(string Code, int Position)> Countries =>
        _countries.Values.OrderBy(c => c.Position).Select(c => (c.CountryCode, c.Position));

    public Task<PreparedCountry?> Find(string countryCode, CancellationToken cancellationToken) =>
        Task.FromResult(_countries.GetValueOrDefault(countryCode));

    public Task<int> NextPosition(CancellationToken cancellationToken) => Task.FromResult(_countries.Count + 1);

    public Task Save(PreparedCountry country, CancellationToken cancellationToken)
    {
        _countries[country.CountryCode] = country;
        return Task.CompletedTask;
    }

    public Task<IReadOnlySet<string>> SiteKeys(string countryCode, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<string>>(
            Sources.Where(s => s.CountryCode == countryCode).Select(s => s.Site.Key).ToHashSet(StringComparer.Ordinal));

    public Task<JobSource> Get(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Sources.SingleOrDefault(s => s.Id == id) ?? throw new JobSourceNotFound());

    public Task<Guid?> FindId(string countryCode, string siteKey, CancellationToken cancellationToken) =>
        Task.FromResult(Sources.SingleOrDefault(s => s.CountryCode == countryCode && s.Site.Key == siteKey)?.Id);

    public Task Save(JobSource source, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task Add(IReadOnlyList<JobSource> sources, CancellationToken cancellationToken)
    {
        foreach (var source in sources)
        {
            if (Sources.Any(s => s.CountryCode == source.CountryCode && s.Site.Key == source.Site.Key))
            {
                throw new UniqueConstraintConflict();
            }

            Sources.Add(source);
        }

        return Task.CompletedTask;
    }
}