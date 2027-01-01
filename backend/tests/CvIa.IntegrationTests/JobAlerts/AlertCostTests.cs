#pragma warning disable EF1002, EF1003, CA1861, CA2100, CA1515, CA1305
using System.Diagnostics;
using System.Net;

using CvIa.Domain.JobOffers;
using CvIa.IntegrationTests.Infrastructure;

using Npgsql;

namespace CvIa.IntegrationTests.JobAlerts;

/// <summary>UC-121 A1 et A2 : ce qu'un compte gratuit peut faire lire et trier.</summary>
public sealed class AlertCostTests(PostgresFixture postgres) : AlertAbuseBase(postgres)
{
    private Task<int> Heavy(int count) => Api.Sql($$"""
        INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until)
        SELECT ('00000000-0000-7000-8000-' || lpad(n::text, 12, '0'))::uuid, 'CM', false, false, ARRAY['trade:2411','town:douala'], '2026-12-25', '2027-03-01' FROM generate_series(1, {{count}}) n;
        INSERT INTO job_posting_contents (posting_id, sheet, body, added_on)
        SELECT ('00000000-0000-7000-8000-' || lpad(n::text, 12, '0'))::uuid,
               jsonb_build_object('title', 'Comptable', 'company', 'Sawa ' || n, 'location', 'Douala', 'contractType', '', 'missions', jsonb_build_array('Tenir les comptes.'), 'skills', jsonb_build_array(), 'education', '', 'experience', '', 'language', 'fr', 'deadline', NULL),
               left((SELECT string_agg(md5(n::text || '-' || k::text), ' ') FROM generate_series(1, 460) k), {{JobOfferRules.MaxText}}), '2026-12-25'
        FROM generate_series(1, {{count}}) n;
        INSERT INTO job_posting_fingerprints (fingerprint, posting_id) SELECT 'p' || n, ('00000000-0000-7000-8000-' || lpad(n::text, 12, '0'))::uuid FROM generate_series(1, {{count}}) n;
        """);

    [Fact]
    public async Task Showing_how_many_offers_there_are_reads_no_text()
    {
        var access = await Candidate();
        await Heavy(400);
        await Save(access, Alert(contractType: "cdi"));
        await Save(access, Alert(town: ""));
        await Round();
        Hook.Seen.Clear();

        var mine = await Api.Read(access, Alerts);

        Assert.True(Total(mine).Offers > 0);
        Assert.Contains(Hook.Seen, sql => sql.Contains("search_words", StringComparison.Ordinal));
        Assert.DoesNotContain(Hook.Seen, sql => sql.Contains("t.body", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_reading_gives_up_after_two_seconds()
    {
        var access = await Candidate();
        await Many(3);
        await Save(access, Alert());
        await Round();
        await using var other = new NpgsqlConnection(Connection);
        await other.OpenAsync(Ct);
        await using var tx = await other.BeginTransactionAsync(Ct);
        await using (var take = new NpgsqlCommand("LOCK TABLE job_postings IN ACCESS EXCLUSIVE MODE", other, tx))
        {
            await take.ExecuteNonQueryAsync(Ct);
        }

        var watch = Stopwatch.StartNew();
        var reading = Api.Send(access, HttpMethod.Get, Alerts);
        await Task.WhenAny(reading, Task.Delay(TimeSpan.FromSeconds(6), Ct));
        var isDone = reading.IsCompleted;
        await tx.RollbackAsync(Ct);
        using var answer = await reading;
        Assert.True(isDone, "la lecture attend sans borne");
    }

    [Fact]
    public async Task Nothing_close_means_one_ranking_a_day_even_when_the_alert_changes()
    {
        var access = await Candidate();
        var id = await Save(access, Alert());
        await Many(6, "Comptable");
        for (var n = 0; n < 5; n++)
        {
            await Round();
            await Api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Alerts}/{id}");
            await Save(access, Alert(town: n % 2 == 0 ? "" : "Douala"), id);
            Api.Time.Advance(TimeSpan.FromMinutes(1));
        }

        Assert.Equal((1, 0), (Ranker.Ranks, await Obtained(await Api.UserId(access))));
    }

    [Fact]
    public async Task A_hundred_accounts_that_fail_keep_the_others_from_passing()
    {
        var stuck = await Candidate();
        var stuckId = await Api.UserId(stuck);
        await Save(stuck, Alert());
        var fine = await Candidate("677777777");
        await Save(fine, Alert());
        await Many(6);
        // Un CV illisible : le tour de ce compte échoue à chaque fois.
        await Api.Sql($"UPDATE global_cvs SET content = '[]' WHERE user_id = '{stuckId}'");
        for (var n = 0; n < 3; n++)
        {
            await Round();
        }

        Assert.Equal(1, await Number("SELECT count(*)::int FROM daily_notices"));
    }
}