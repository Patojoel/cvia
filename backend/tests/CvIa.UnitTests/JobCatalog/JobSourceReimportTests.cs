using CvIa.Application.JobCatalog;
using CvIa.Application.JobCatalog.Commands.ImportJobSources;
using CvIa.Application.JobCatalog.Commands.SeedDemoJobSources;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-119 R4 : importer de nouveau ajoute les nouvelles sources et ne touche pas aux autres.</summary>
public sealed class JobSourceReimportTests
{
    private static readonly Guid Admin = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");

    private readonly InMemoryJobCatalog _catalog = new();
    private readonly FixedSourceListFile _file = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 31, 9, 0, 0, TimeSpan.Zero));
    private readonly JobSourceImporter _importer;

    public JobSourceReimportTests() => _importer = new(_catalog, _catalog, new SequentialIdGenerator(), _clock);

    [Fact]
    public async Task Importing_again_adds_the_new_sources_and_leaves_the_known_ones_as_they_were()
    {
        _file.Rows.Add(Row("https://a.exemple.test", "Ancien nom"));
        await Import("SN");
        var first = Assert.Single(_catalog.Sources);
        _file.Rows[0] = Row("https://www.a.exemple.test/", "Nouveau nom");
        _file.Rows.Add(Row("https://b.exemple.test", "Autre"));

        var response = await Import("SN");

        Assert.Equal((1, 1, 0), (response.Added, response.Known, response.WithoutAddress));
        Assert.Equal(2, _catalog.Sources.Count);
        Assert.Same(first, _catalog.Sources[0]);
        Assert.Equal("Ancien nom", _catalog.Sources[0].Name);
    }

    [Fact]
    public async Task A_country_prepared_by_an_import_goes_after_the_others()
    {
        _file.Rows.Add(Row("https://a.exemple.test", "Une"));

        await Import("GA");
        await Import("BJ");

        Assert.Equal([("GA", 1), ("BJ", 2)], _catalog.Countries);
    }

    [Fact]
    public async Task A_refused_list_prepares_no_country_and_adds_no_source()
    {
        _file.Rows.Add(Row("https://a.exemple.test", "Une") with { CountryCode = "SN" });

        await Assert.ThrowsAsync<JobSourceListWrongCountry>(() => Import("CM"));

        Assert.Empty(_catalog.Countries);
        Assert.Empty(_catalog.Sources);
    }

    [Fact]
    public async Task A_file_over_five_megabytes_is_not_even_read()
    {
        _file.Rows.Add(Row("https://a.exemple.test", "Une"));

        await Assert.ThrowsAsync<JobSourceListTooLarge>(() => Import("CM", new byte[5_242_881]));

        Assert.Empty(_catalog.Sources);
    }

    [Fact]
    public async Task The_demonstration_adds_invented_sites_to_check_once()
    {
        var seed = new SeedDemoJobSourcesHandler(_importer);

        var first = await seed.Handle(new SeedDemoJobSourcesCommand(), TestContext.Current.CancellationToken);
        var again = await seed.Handle(new SeedDemoJobSourcesCommand(), TestContext.Current.CancellationToken);

        Assert.Equal((8, 0), (first.Added, again.Added));
        Assert.Equal((5, 3), (_catalog.Sources.Count(s => s.CountryCode == "CM"), _catalog.Sources.Count(s => s.CountryCode == "CA")));
        Assert.All(_catalog.Sources, s => Assert.EndsWith(".exemple.test", new Uri(s.Site.Url).Host, StringComparison.Ordinal));
        Assert.All(_catalog.Sources, s => Assert.Equal(("to_check", (Guid?)null), (s.Step, s.StepRequestedBy)));
    }

    private Task<ImportJobSourcesResponse> Import(string country, byte[]? content = null) =>
        new ImportJobSourcesHandler(_file, _importer).Handle(
            new ImportJobSourcesCommand(Admin, country, content ?? [1], IsCountryConfirmed: true), TestContext.Current.CancellationToken);

    private static SourceListRow Row(string url, string name) => new(Name: name, SiteUrl: url);
}