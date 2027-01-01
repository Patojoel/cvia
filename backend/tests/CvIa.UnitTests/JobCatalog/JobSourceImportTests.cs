using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.UnitTests.Fakes;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-119 R2 à R5 : ce qu'une liste importée ajoute, laisse de côté ou fait refuser.</summary>
public sealed class JobSourceImportTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Admin = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");

    private readonly SequentialIdGenerator _ids = new();

    [Theory]
    [InlineData("SN", null)]
    [InlineData(null, "Sénégal")]
    [InlineData("SN", "Cameroun")]
    public void Refuses_the_list_of_another_country(string? code, string? name)
    {
        var rows = new[] { Row("https://a.exemple.test", "CM"), Row("https://b.exemple.test", code, name) };

        Assert.Throws<JobSourceListWrongCountry>(() => Import("CM", rows));
    }

    [Fact]
    public void Refuses_another_country_even_when_the_administrator_confirms()
    {
        Assert.Throws<JobSourceListWrongCountry>(
            () => Import("CM", [Row("https://a.exemple.test"), Row("https://b.exemple.test", "SN")], isCountryConfirmed: true));
    }

    [Fact]
    public void Refuses_a_list_that_does_not_say_its_country_until_it_is_confirmed()
    {
        var rows = new[] { Row("https://a.exemple.test") };

        Assert.Throws<JobSourceListCountryUnsaid>(() => Import("CM", rows));
        Assert.Single(Import("CM", rows, isCountryConfirmed: true).Added);
    }

    [Fact]
    public void Accepts_a_list_that_only_names_the_country()
    {
        Assert.Single(Import("CA", [Row("https://a.exemple.test", name: "Canada")]).Added);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1_001)]
    public void Refuses_an_empty_list_or_one_of_more_than_a_thousand_rows(int count)
    {
        var rows = Enumerable.Range(0, count).Select(i => Row($"https://s{i}.exemple.test", "CM")).ToList();

        Assert.Throws<JobSourceListInvalid>(() => Import("CM", rows));
    }

    [Fact]
    public void Accepts_a_thousand_rows()
    {
        var rows = Enumerable.Range(0, 1_000).Select(i => Row($"https://s{i}.exemple.test", "CM")).ToList();

        Assert.Equal(1_000, Import("CM", rows).Added.Count);
    }

    [Fact]
    public void Refuses_a_file_of_more_than_five_megabytes()
    {
        Assert.Throws<JobSourceListTooLarge>(() => JobSourceList.ThrowIfTooLarge(5_242_881));
        JobSourceList.ThrowIfTooLarge(5_242_880);
    }

    [Fact]
    public void Leaves_aside_and_counts_the_rows_without_a_valid_address_and_those_already_known()
    {
        var rows = new[]
        {
            Row("https://www.emploi.exemple.test/", "CM"),
            Row("http://emploi.exemple.test", "CM"),
            Row("https://connu.exemple.test/offres", "CM"),
            Row("À confirmer", "CM"),
            Row(null, "CM"),
            Row("https://nouveau.exemple.test", "CM"),
        };

        var import = Import("CM", rows, known: ["connu.exemple.test/offres"]);

        Assert.Equal((2, 2, 2), (import.Added.Count, import.Known, import.WithoutAddress));
        Assert.Equal(["emploi.exemple.test", "nouveau.exemple.test"], import.Added.Select(s => s.Site.Key));
    }

    [Fact]
    public void An_imported_source_is_to_check_whatever_the_file_says_and_keeps_how_to_read_it()
    {
        var row = Row("https://a.exemple.test", "CA") with
        {
            Name = "Emplois",
            Category = "Gouvernement",
            ListUrl = "https://a.exemple.test/offres",
            Mode = "api",
            Platform = "workday_cxs",
            LinkFilter = "/job/",
            RequestBody = """{"limit":20}""",
        };

        var source = Assert.Single(Import("CA", [row]).Added);

        Assert.Equal(("to_check", Admin, Now), (source.Step, source.StepRequestedBy, source.StepAt));
        Assert.Equal(("CA", "Emplois", "Gouvernement"), (source.CountryCode, source.Name, source.Category));
        Assert.Equal(
            new SourceAccess("https://a.exemple.test/offres", "api", "workday_cxs", "/job/", """{"limit":20}""", 1),
            source.Access);
    }

    [Fact]
    public void Ignores_a_list_address_a_mode_or_a_setting_that_cannot_be_used()
    {
        var row = Row("https://a.exemple.test", "CM") with
        {
            Name = null,
            ListUrl = "file:///etc/passwd",
            Mode = "telnet",
            RequestBody = new string('x', 4_001),
        };

        var source = Assert.Single(Import("CM", [row]).Added);

        Assert.Equal("a.exemple.test", source.Name);
        Assert.Equal(new SourceAccess(null, null, null, null, null, 1), source.Access);
    }

    [Fact]
    public void Says_who_imported_what_country_with_three_numbers_and_nothing_from_the_file()
    {
        var country = PreparedCountry.Prepare("CM", 1);

        country.Import([Row("https://a.exemple.test", "CM"), Row(null, "CM")], new HashSet<string>(), false, Admin, _ids.NewId, Now);

        var fact = Assert.IsType<JobSourcesImported>(Assert.Single(country.PullEvents()));
        Assert.Equal(("job_sources.imported", "CM", Admin, Now), (fact.Action, fact.TargetId, fact.ActorId, fact.OccurredAt));
        Assert.Equal(
            ["added=1", "known=0", "withoutAddress=1"],
            fact.Changes.Select(c => $"{c.Field}={c.After}"));
    }

    [Theory]
    [InlineData("https://www.Minfopra.gov.cm/", "minfopra.gov.cm")]
    [InlineData("http://minfopra.gov.cm", "minfopra.gov.cm")]
    [InlineData("https://www.canada.ca/fr/services/emplois/", "canada.ca/fr/services/emplois")]
    [InlineData("https://a.exemple.test:443/jobs?lang=fr#top", "a.exemple.test/jobs?lang=fr")]
    public void Recognizes_the_same_site_without_scheme_www_or_final_slash(string url, string key)
    {
        Assert.Equal(key, SiteAddress.TryParse(url)?.Key);
    }

    [Theory]
    [InlineData("ftp://a.exemple.test")]
    [InlineData("javascript:alert(1)")]
    [InlineData("www.exemple.test")]
    [InlineData("/offres")]
    [InlineData("https://nom:secret@a.exemple.test")]
    [InlineData("https://127.0.0.1/")]
    [InlineData("https://2130706433/")]
    [InlineData("https://127.0.0.1./")]
    [InlineData("https://10.0.0.5/admin")]
    [InlineData("https://[::1]/")]
    [InlineData("https://localhost:5432")]
    [InlineData("https://imprimante")]
    [InlineData("https://a.exemple.test:8443/jobs")]
    [InlineData("http://a.exemple.test:8080/")]
    [InlineData("https://a.exemple.test:22/")]
    [InlineData("https://serveur.local/")]
    [InlineData("https://base.internal/")]
    [InlineData("https://a.localhost/")]
    [InlineData("https://a.exemple.test/a b")]
    [InlineData("https://a.exemple.test/‮gpj.exe")]
    public void Refuses_an_address_that_is_not_a_public_web_page(string url)
    {
        Assert.Null(SiteAddress.TryParse(url));
    }

    [Theory]
    [InlineData("https://a\uFFFD.exemple.test/")]
    [InlineData("https://a\uFF0F.exemple.test/")]
    public void UC119_R3_an_address_whose_name_cannot_be_written_is_no_address(string url)
    {
        Assert.Null(SiteAddress.TryParse(url));
    }

    [Fact]
    public void UC119_R3_a_name_too_long_to_be_written_is_no_address()
    {
        Assert.Null(SiteAddress.TryParse($"https://{new string('é', 70)}.exemple.test/"));
    }

    [Fact]
    public void UC119_R3_the_address_kept_is_written_with_the_name_the_network_reads()
    {
        var address = SiteAddress.TryParse("https://caf\u00e9.exemple.test/offres?q=1#haut");

        Assert.Equal("https://xn--caf-dma.exemple.test/offres?q=1#haut", address?.Url);
        Assert.Equal("xn--caf-dma.exemple.test/offres?q=1", address?.Key);
    }

    [Fact]
    public void UC119_R2_a_source_named_after_its_host_keeps_a_bounded_name()
    {
        var host = string.Join('.', Enumerable.Repeat(new string('a', 60), 4)) + ".test";

        var source = Assert.Single(Import("CM", [Row($"https://{host}/", "CM") with { Name = null }]).Added);

        Assert.Equal(host[..200], source.Name);
    }

    [Theory]
    [InlineData("cm")]
    [InlineData("CM\n")]
    [InlineData("ZZ")]
    [InlineData("CMR")]
    [InlineData("É1")]
    [InlineData("")]
    public void UC119_R2_only_a_known_country_can_be_prepared(string code)
    {
        Assert.Throws<JobSourceCountryUnknown>(() => PreparedCountry.Prepare(code, 1));
    }

    [Theory]
    [InlineData(0xFE00)]
    [InlineData(0xFE0F)]
    [InlineData(0xE0100)]
    [InlineData(0xE01EF)]
    [InlineData(0x115F)]
    [InlineData(0x1160)]
    [InlineData(0x3164)]
    [InlineData(0xFFA0)]
    public void UC119_R2_variation_selectors_and_hangul_fillers_are_removed(int invisible)
    {
        Assert.Equal("ab", SourceText.Clean("a" + char.ConvertFromUtf32(invisible) + "b", 100));
    }

    [Theory]
    [InlineData("platform", 50)]
    [InlineData("linkFilter", 500)]
    [InlineData("requestBody", 4_000)]
    public void UC119_R2_a_reading_setting_longer_than_its_bound_is_left_aside_not_cut(string setting, int bound)
    {
        var tooLong = new string('x', bound) + " y";
        var row = Row("https://a.exemple.test", "CM") with
        {
            Platform = setting == "platform" ? tooLong : null,
            LinkFilter = setting == "linkFilter" ? tooLong : null,
            RequestBody = setting == "requestBody" ? tooLong : null,
        };

        var source = Assert.Single(Import("CM", [row]).Added);

        Assert.Equal(new SourceAccess(null, null, null, null, null, 1), source.Access);
    }

    [Fact]
    public void Refuses_an_address_longer_than_2048_characters()
    {
        Assert.Null(SiteAddress.TryParse("https://a.exemple.test/" + new string('a', 2_026)));
        Assert.NotNull(SiteAddress.TryParse("https://a.exemple.test/" + new string('a', 2_025)));
    }

    [Fact]
    public void Cleans_control_and_writing_direction_characters_and_bounds_a_text()
    {
        Assert.Equal("Offres du Cameroun", SourceText.Clean("  Offres\u0000 du‮\r\n\t Cameroun​ ", 100));
        Assert.Equal("Offr", SourceText.Clean("Offres", 4));
        Assert.Equal("ab", SourceText.Clean("ab😀", 3));
        Assert.Null(SourceText.Clean(" ‏\u0007 ", 100));
        Assert.Null(SourceText.Clean(null, 100));
    }

    private SourceImport Import(
        string country, IReadOnlyList<SourceListRow> rows, bool isCountryConfirmed = false, IEnumerable<string>? known = null) =>
        PreparedCountry.Prepare(country, 1)
            .Import(rows, (known ?? []).ToHashSet(StringComparer.Ordinal), isCountryConfirmed, Admin, _ids.NewId, Now);

    private static SourceListRow Row(string? url, string? code = null, string? name = null) =>
        new(Name: "Une source", SiteUrl: url, CountryCode: code, CountryName: name);
}