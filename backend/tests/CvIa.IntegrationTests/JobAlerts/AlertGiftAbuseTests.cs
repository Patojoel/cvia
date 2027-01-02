#pragma warning disable EF1002, EF1003, CA1861, CA2100, CA1515, CA1305
using System.Net;

using CvIa.IntegrationTests.Infrastructure;

namespace CvIa.IntegrationTests.JobAlerts;

/// <summary>UC-121 A3 : trois offres gratuites par jour et par compte, quoi que le compte change.</summary>
public sealed class AlertGiftAbuseTests(PostgresFixture postgres) : AlertAbuseBase(postgres)
{
    private async Task OpenAll(string access)
    {
        foreach (var offer in Offers(await Api.Read(access, Alerts)))
        {
            await Api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"{Alerts}/offers/{offer.GetProperty("id").GetGuid()}/offer");
        }
    }

    [Fact]
    public async Task After_the_round_a_recreated_or_changed_alert_gives_nothing_more()
    {
        var access = await Candidate();
        var userId = await Api.UserId(access);
        var id = await Save(access, Alert());
        await Many(12);
        await Many(5, "Caissier", "'trade:5230','town:douala'", "Caisse");
        await Round();
        await OpenAll(access);
        for (var n = 0; n < 3; n++)
        {
            await Api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Alerts}/{id}");
            await Save(access, Alert(), id);
            await Save(access, Alert(job: "Caissier"), id);
            Api.Time.Advance(TimeSpan.FromMinutes(1));
            await Round();
        }

        Assert.Equal(3, await Obtained(userId));
        Assert.Equal(1, Ranker.Ranks);
    }

    [Fact]
    public async Task An_account_deleted_while_the_round_runs_is_neither_ranked_nor_mailed()
    {
        var first = await Candidate();
        var gone = await Candidate("677777777");
        await Api.VerifyEmail(gone, "partie@exemple.test");
        await Save(first, Alert());
        await Save(gone, Alert());
        await Many(9);
        Ranker.BeforeRank = async call =>
        {
            if (call == 1)
            {
                await Api.Sql($"INSERT INTO user_deletions (user_id, requested_at, confirmed_by) SELECT id, now(), 'sms' FROM users");
            }
        };
        await Round();

        Assert.Equal((1, 0), (Ranker.Ranks, Mailer.Sent.Count));
    }

    [Fact]
    public async Task An_account_deleted_during_its_own_ranking_is_not_mailed()
    {
        var gone = await Candidate();
        await Api.VerifyEmail(gone, "partie@exemple.test");
        var goneId = await Api.UserId(gone);
        await Save(gone, Alert());
        await Many(9);
        Ranker.BeforeRank = async _ =>
            await Api.Sql($"INSERT INTO user_deletions (user_id, requested_at, confirmed_by) VALUES ('{goneId}', now(), 'sms')");
        await Round();

        Assert.Equal((1, 0), (Ranker.Ranks, Mailer.Sent.Count));
        Assert.Equal(0, await Number($"SELECT count(*)::int FROM daily_notices WHERE user_id = '{goneId}'"));
    }

    [Fact]
    public async Task More_than_three_alerts_asked_together()
    {
        var access = await Candidate(credits: 50);
        var userId = await Api.UserId(access);
        await Many(12);
        await Task.WhenAll(Enumerable.Range(0, 12).Select(n => Api.Send(access, HttpMethod.Put, $"{Alerts}/{Guid.CreateVersion7()}", Alert())));
        await Round();
        var mine = await Api.Read(access, Alerts);
        Assert.Equal(3, await Obtained(userId));
        Assert.True(mine.GetProperty("alerts").GetArrayLength() <= 3, $"{mine.GetProperty("alerts").GetArrayLength()} alertes");
    }

    [Fact]
    public async Task Midnight_utc_and_one_in_douala_give_nothing_before_the_next_round()
    {
        var access = await Candidate(credits: 50);
        var userId = await Api.UserId(access);
        var id = await Save(access, Alert());
        await Many(8);
        Api.Time.Advance(TimeSpan.FromHours(8.9));
        await Round();
        Assert.Equal(3, await Obtained(userId));
        foreach (var hours in new[] { 5.2, 1.0, 1.0, 4.0 })
        {
            Api.Time.Advance(TimeSpan.FromHours(hours));
            access = await Api.SignUp();
            await Api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Alerts}/{id}");
            await Save(access, Alert(), id);
            await Round();
        }

        Assert.Equal(3, await Obtained(userId));
        Assert.Equal((0, 0), Total(await Api.Read(access, Alerts)));
    }
}