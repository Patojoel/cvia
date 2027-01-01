using CvIa.Application.JobCatalog.Commands.CheckJobSourceRobots;
using CvIa.Application.JobCatalog.Commands.SaveJobSourceRobots;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-119 R6 : robots.txt est lu par le service, jamais saisi.</summary>
public sealed class JobSourceRobotsCheckTests : ICommandDispatcher, IRobotsFile
{
    private static readonly Guid Admin = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");

    private readonly InMemoryJobCatalog _catalog = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 31, 9, 0, 0, TimeSpan.Zero));
    private readonly List<Uri> _asked = [];
    private readonly RobotsFile _answer = new(RobotsAnswer.Found, "User-agent: *\nCrawl-delay: 10\nDisallow: /prive");

    public bool IsOn { get; private set; } = true;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UC119_R6_the_answer_of_the_site_is_kept_with_its_delay()
    {
        var source = await Source("https://a.exemple.test/offres");

        var response = await Check(source);

        Assert.Equal(new SaveJobSourceRobotsResponse("allowed", 10, _clock.GetUtcNow()), response);
        Assert.Equal("https://a.exemple.test/offres", source.Robots?.CheckedUrl);
        Assert.Equal("https://a.exemple.test/offres", Assert.Single(_asked).AbsoluteUri);
    }

    [Fact]
    public async Task UC119_R6_without_a_contact_address_no_site_is_asked()
    {
        var source = await Source("https://a.exemple.test/offres");
        IsOn = false;

        await Assert.ThrowsAsync<JobSiteReadingOff>(() => Check(source));

        Assert.Empty(_asked);
        Assert.Null(source.Robots);
    }

    [Fact]
    public async Task UC119_R6_a_source_without_list_address_has_nothing_to_check()
    {
        var source = await Source(listUrl: null);

        await Assert.ThrowsAsync<JobSourceLinkInvalid>(() => Check(source));

        Assert.Empty(_asked);
    }

    public Task<RobotsFile> Read(Uri page, CancellationToken cancellationToken)
    {
        _asked.Add(page);
        return Task.FromResult(_answer);
    }

    public async Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken) =>
        (TResponse)(object)await new SaveJobSourceRobotsHandler(_catalog, new SequentialIdGenerator(), _clock)
            .Handle((SaveJobSourceRobotsCommand)(object)command, cancellationToken);

    private Task<SaveJobSourceRobotsResponse> Check(JobSource source) =>
        new CheckJobSourceRobotsHandler(_catalog, this, this).Handle(new CheckJobSourceRobotsCommand(Admin, source.Id), Ct);

    private async Task<JobSource> Source(string? listUrl)
    {
        var import = PreparedCountry.Prepare("CM", 1).Import(
            [new SourceListRow(SiteUrl: "https://a.exemple.test", ListUrl: listUrl, Mode: "html", CountryCode: "CM")],
            new HashSet<string>(), false, Admin, new SequentialIdGenerator().NewId, _clock.GetUtcNow());
        await _catalog.Add(import.Added, Ct);
        return import.Added[0];
    }
}