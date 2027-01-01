using System.Data.Common;

using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CvIa.IntegrationTests.JobCatalog;

/// <summary>UC-120 R1 et R14 : un passage coupé reprend sans rien doubler ni repayer, sur PostgreSQL réel.</summary>
public sealed class NightPassResumeTests(PostgresFixture postgres)
{
    private const string Host = "a.nuit.test";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static void Postings(NightFixture night, int count)
    {
        var items = Enumerable.Range(1, count).Select(n => ($"/job/{NightSite.Number(n)}", $"Poste {NightSite.Number(n)}")).ToArray();
        night.Site.Feed(Host, items);
        foreach (var (path, title) in items)
        {
            night.Site.Plain(Host, path, title);
        }
    }

    private sealed class StopAfterFirstListBatch(CancellationTokenSource stop) : DbCommandInterceptor
    {
        public override async ValueTask<int> NonQueryExecutedAsync(
            DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("INSERT INTO source_pages", StringComparison.Ordinal))
            {
                await stop.CancelAsync();
            }

            return result;
        }
    }

    [Fact]
    public async Task UC120_R1_a_list_cut_between_two_batches_is_read_again_and_nothing_is_doubled()
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        await using var night = await NightFixture.Start(postgres, new StopAfterFirstListBatch(stop));
        var source = await night.Source(Host);
        var items = Enumerable.Range(1, 60).Select(n => ($"/job/{NightSite.Number(n)}", $"Poste {NightSite.Number(n)}")).ToArray();
        night.Site.Feed(Host, items);
        foreach (var (path, title) in items)
        {
            night.Site.Structured(Host, path, title);
        }

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => night.Night(stop.Token));
        var cut = (await night.Count("source_pages"), await night.Number(source, "listed"));
        await night.Night();

        Assert.Equal((50, 0), cut);
        Assert.Equal((60, 60, 60), (await night.Count("source_pages"), await night.Number(source, "listed"), await night.Count("job_postings")));
        Assert.Equal(2, night.Site.Asked($"https://{Host}/jobs.xml"));
    }

    [Fact]
    public async Task UC120_R1_a_pass_cut_between_two_writes_resumes_without_reading_twice()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Postings(night, 5);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var pages = 0;
        night.Site.OnRequest = async (url, token) =>
        {
            if (url.Contains("/job/", StringComparison.Ordinal) && ++pages == 3)
            {
                await stop.CancelAsync();
                token.ThrowIfCancellationRequested();
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => night.Night(stop.Token));
        var written = await night.Count("job_postings");
        var open = await night.Ended(source);
        night.Site.OnRequest = null;
        var status = await night.Night();

        Assert.Equal((2, "open", "done"), (written, open, status));
        Assert.Equal((5, 5, 5), (await night.Count("job_postings"), night.Assistant.Reads.Count, night.Assistant.Reads.Distinct().Count()));
        Assert.Equal(("done", 5, 5), (await night.Ended(source), await night.Number(source, "added"), await night.Number(source, "listed")));
        // La liste écrite en entier n'est pas relue.
        Assert.Equal(1, night.Site.Asked($"https://{Host}/jobs.xml"));
        Assert.Equal(1, await night.Count("source_readings"));
    }

    [Fact]
    public async Task UC120_R1_cut_during_an_ai_call_the_postings_already_written_are_never_paid_again()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        Postings(night, 5);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        night.Assistant.OnRead = async (_, token) =>
        {
            if (night.Assistant.Reads.Count == 3)
            {
                await stop.CancelAsync();
                token.ThrowIfCancellationRequested();
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => night.Night(stop.Token));
        var paid = night.Assistant.Reads.Take(2).ToList();
        night.Assistant.OnRead = null;
        await night.Night();

        Assert.Equal((5, 6), (await night.Count("job_postings"), night.Assistant.Reads.Count));
        Assert.All(paid, title => Assert.Single(night.Assistant.Reads, read => read == title));
        Assert.Equal(6, await night.Count("ai_calls"));
    }

    [Fact]
    public async Task UC120_R14_the_cap_counts_the_calls_made_before_the_cut()
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxAiReadingsPerNight", "3"));
        var source = await night.Source(Host);
        Postings(night, 5);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        night.Assistant.OnRead = async (_, token) =>
        {
            if (night.Assistant.Reads.Count == 2)
            {
                await stop.CancelAsync();
                token.ThrowIfCancellationRequested();
            }
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => night.Night(stop.Token));
        night.Assistant.OnRead = null;
        await night.Night();
        await night.Night();

        // Trois appels, l'appel coupé compris : deux annonces, trois attendent.
        Assert.Equal((3, 2, 3), (night.Assistant.Reads.Count, await night.Count("job_postings"), await night.Number(source, "waiting")));
    }

    [Fact]
    public async Task UC120_R1_two_passes_at_once_and_only_one_works()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        Postings(night, 1);
        var reached = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        night.Site.OnRequest = async (url, _) =>
        {
            if (url.EndsWith("/job/1", StringComparison.Ordinal))
            {
                reached.TrySetResult();
                await release.Task;
            }
        };

        var first = night.Night();
        await reached.Task;
        var second = await night.Night();
        release.SetResult();

        Assert.Equal(("done", "already_running"), (await first, second));
        Assert.Equal((1, 1), (night.Assistant.Reads.Count, night.Site.Asked($"https://{Host}/jobs.xml")));
    }

    [Fact]
    public async Task UC120_R1_at_the_end_of_the_night_what_is_left_waits_for_the_next_one()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Postings(night, 4);
        night.Site.OnRequest = (url, token) =>
        {
            if (url.Contains("/job/", StringComparison.Ordinal) && night.Assistant.Reads.Count == 1)
            {
                night.Clock.Advance(TimeSpan.FromHours(6));
                token.ThrowIfCancellationRequested();
            }

            return Task.CompletedTask;
        };

        var status = await night.Night();

        Assert.Equal(("done", "cut night_over", 3), (status, await night.Ended(source), await night.Number(source, "waiting")));
        Assert.Equal(1, await night.Count("job_postings"));

        night.Site.OnRequest = null;
        night.Clock.Advance(TimeSpan.FromHours(18));
        await night.Night();
        Assert.Equal((4, 4), (await night.Count("job_postings"), night.Assistant.Reads.Count));
    }

    [Fact]
    public async Task A_slow_source_takes_one_place_and_each_page_has_its_own_time_limit()
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxParallelSites", "2"));
        var slow = await night.Source("lent.nuit.test");
        var second = await night.Source("b.nuit.test");
        var third = await night.Source("c.nuit.test");
        foreach (var host in new[] { "lent.nuit.test", "b.nuit.test", "c.nuit.test" })
        {
            night.Site.Feed(host, ("/job/1", "Comptable"));
            night.Site.Structured(host, "/job/1", "Comptable", town: host[..1]);
        }

        var hanging = new TaskCompletionSource();
        night.Site.OnRequest = async (url, token) =>
        {
            if (url == "https://lent.nuit.test/jobs.xml")
            {
                hanging.TrySetResult();
                await Task.Delay(Timeout.Infinite, token);
            }
        };

        var pass = night.Night();
        await hanging.Task;
        // Les deux autres sont lues pendant que la première est bloquée : elle n'occupe qu'une place.
        while (night.Site.Asked("https://b.nuit.test/jobs.xml") + night.Site.Asked("https://c.nuit.test/jobs.xml") < 2)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), Ct);
        }

        night.Clock.Advance(TimeSpan.FromSeconds(16));

        Assert.Equal("done", await pass);
        Assert.Equal(("failed unreachable", "done", "done"), (await night.Ended(slow), await night.Ended(second), await night.Ended(third)));
        Assert.Equal(2, await night.Count("job_postings"));
    }

    [Fact]
    public async Task A_source_made_of_slow_pages_is_cut_when_its_total_time_is_up()
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxSourceMinutes", "1"));
        var source = await night.Source(Host);
        Postings(night, 12);
        // Chaque page reste sous sa propre limite ; ensemble, elles dépassent celle de la source.
        night.Site.OnRequest = (url, token) =>
        {
            if (url.Contains("/job/", StringComparison.Ordinal))
            {
                night.Clock.Advance(TimeSpan.FromSeconds(14));
            }

            token.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        };

        var status = await night.Night();

        Assert.Equal(("done", "cut time_limit"), (status, await night.Ended(source)));
        Assert.InRange(await night.Count("job_postings"), 3, 5);
        Assert.Equal(12 - await night.Count("job_postings"), await night.Number(source, "waiting"));
    }

    [Fact]
    public async Task A_source_stuck_in_a_reading_that_ignores_the_stop_does_not_hold_the_night()
    {
        await using var night = await NightFixture.Start(postgres);
        var stuck = await night.Source("bloque.nuit.test");
        var other = await night.Source(Host);
        Postings(night, 1);
        using var release = new ManualResetEventSlim();
        var reached = new TaskCompletionSource();
        night.Site.OnRequest = (url, _) =>
        {
            if (url == "https://bloque.nuit.test/jobs.xml" && !release.IsSet)
            {
                reached.TrySetResult();
                release.Wait(TimeSpan.FromMinutes(2), CancellationToken.None);
            }

            return Task.CompletedTask;
        };

        var pass = night.Night();
        await reached.Task;
        // La liste de l'autre source est écrite : seule la source bloquée lit encore.
        while (await night.Count("source_reading_counts WHERE kind = 'listed'") == 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), Ct);
        }

        await Task.Delay(TimeSpan.FromSeconds(1), Ct);
        night.Clock.Advance(TimeSpan.FromMinutes(61));
        var status = await pass.WaitAsync(TimeSpan.FromSeconds(40), Ct);
        var (ended, done) = (await night.Ended(stuck), await night.Ended(other));
        release.Set();

        Assert.Equal(("done", "failed too_slow", "done"), (status, ended, done));
        Assert.Equal(1, await night.Count("job_postings"));
    }
}