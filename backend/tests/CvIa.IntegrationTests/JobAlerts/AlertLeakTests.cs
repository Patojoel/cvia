#pragma warning disable EF1002, EF1003, CA1861, CA2100, CA1515, CA1305, CA1304, CA1311
using System.Net;

using CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;
using CvIa.Application.Notifications.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Notifications.Mail;
using CvIa.Infrastructure.Shared.Email;
using CvIa.IntegrationTests.Infrastructure;

using MimeKit;

namespace CvIa.IntegrationTests.JobAlerts;

/// <summary>UC-121 A3 : rien d'une offre avant de l'avoir payée, et aucun titre hostile dans l'e-mail.</summary>
public sealed class AlertLeakTests(PostgresFixture postgres) : AlertAbuseBase(postgres)
{
    private static readonly SmtpOptions Smtp = new() { Host = "localhost", From = "CV IA <no-reply@cvia.local>" };

    [Fact]
    public async Task Offers_not_paid_are_only_numbers_everywhere()
    {
        var access = await Candidate();
        await Api.VerifyEmail(access, "awa@exemple.test");
        await Save(access, Alert());
        await Many(3);
        for (var n = 0; n < 5; n++)
        {
            await Posting("Comptable", $"Secret{(char)('a' + n)}", body: $"CORPSSECRET sur Sage {n}", url: $"https://secret{n}.exemple.test/annonce", email: $"recruteur{n}@secret.test", phone: "699887766");
        }

        // Le test écrit ses annonces en SQL brut, que EF note : seul compte ce qui suit.
        var mark = Logs.Entries.Count;
        await Round();
        using var response = await Api.Send(access, HttpMethod.Get, Alerts);
        var raw = (await response.Content.ReadAsStringAsync(Ct)).ToLowerInvariant();
        Assert.Contains("\"offers\":5", raw, StringComparison.Ordinal);
        Assert.DoesNotContain("secret", raw, StringComparison.Ordinal);
        Assert.DoesNotContain("rh@sawa", raw, StringComparison.Ordinal);
        var mail = Assert.Single(Mailer.Sent);
        Assert.DoesNotContain("secret", SmtpNoticeMailer.Build(mail, Smtp).ToString().ToLowerInvariant(), StringComparison.Ordinal);
        var logs = string.Join("\n", Logs.Entries.Skip(mark).Select(e => e.Text)).ToLowerInvariant();
        Assert.True(logs.Length > 1000);
        Assert.DoesNotContain("corpssecret", logs, StringComparison.Ordinal);
        Assert.DoesNotContain("recruteur0", logs, StringComparison.Ordinal);
        Assert.DoesNotContain("699887766", logs, StringComparison.Ordinal);
        Assert.DoesNotContain("awa@exemple.test", logs, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Changing_an_alert_shares_the_limit_of_the_free_counts()
    {
        var access = await Candidate();
        await Many(5);
        var id = await Save(access, Alert(job: "Vendeur"));
        await Round();
        var free = 0;
        for (var n = 0; n < 65; n++)
        {
            using var counted = await Api.Send(access, HttpMethod.Post, $"{Searches}/count", new { job = $"Metier {(char)('a' + (n / 26))}{(char)('a' + (n % 26))}", town = "", countryCode = "CM", isRemote = false });
            free += counted.StatusCode == HttpStatusCode.OK ? 1 : 0;
        }

        var byAlert = 0;
        var last = 0;
        for (var n = 0; n < 90; n++)
        {
            using var saved = await Api.Send(access, HttpMethod.Put, $"{Alerts}/{id}", Alert(job: n % 2 == 0 ? "Comptable" : "Vendeur", town: n % 4 == 0 ? "Douala" : ""));
            using var read = await Api.Send(access, HttpMethod.Get, Alerts);
            if (saved.StatusCode == HttpStatusCode.OK && read.StatusCode == HttpStatusCode.OK)
            {
                byAlert++;
                last = Math.Max(last, Total(await CandidateApi.Body(read)).Offers);
            }
        }

        Assert.True(byAlert <= 60, $"{byAlert} comptes de plus par l'alerte dans l'heure");
    }

    [Theory]
    [InlineData("Comptable\r\nBcc: victime@exemple.test\r\n\r\n<a href=https://piege.test>ici</a>")]
    [InlineData("Comptable\u2028\u2028Votre compte est bloqué")]
    [InlineData("Comptable piege。com/payer")]
    [InlineData("Comptable piege．com/payer")]
    [InlineData("Comptable piege\u200B.com")]
    [InlineData("Comptable piege\u00AD.com")]
    [InlineData("Comptable p i e g e . c o m")]
    [InlineData("Comptable hxxps piege(.)com")]
    [InlineData("Comptable 6٣9٣9٣0٣0٣0٣0٣0٣0")]
    [InlineData("Comptable 6x9x9x0x0x0x0x0x0")]
    [InlineData("Comptable wa.me/237699000000")]
    [InlineData("Comptable \u202Emoc.egeip")]
    [InlineData("Comptable pi(x)ege.com piege.com.")]
    [InlineData("Comptable http://piege.test:8080/a?b=c")]
    [InlineData("Comptable piege.com:8080")]
    [InlineData("Comptable pie@ge.com ge.test")]
    [InlineData("Comptable {0} {1}")]
    public void A_hostile_title_in_the_mail(string title)
    {
        var offer = new AlertOfferReadModel(Guid.CreateVersion7(), Guid.CreateVersion7(), title, title, title, "", "", null, OfferFitLevels.Close, DateTimeOffset.UnixEpoch, false);
        var mail = SmtpNoticeMailer.Build(
            new NoticeEmail("awa@exemple.test", "fr", [offer], [new DeadlineOffer(Guid.CreateVersion7(), title, title, Today)], "https://cv.exemple.test/app/alerts", new AlertOthers(2, 1)), Smtp);
        var body = mail.TextBody!;
        using var stream = new MemoryStream();
        mail.WriteTo(stream, Ct);
        stream.Position = 0;
        var read = MimeMessage.Load(stream, Ct);
        Assert.Empty(read.Bcc);
        Assert.Single(read.To);
        Assert.Equal(2, body.Split('\n').Count(l => l.StartsWith("- ", StringComparison.Ordinal)));
        Assert.DoesNotMatch(@"piege\.(com|test)|https?://piege|237699|69900|699000", body);
        Assert.DoesNotContain('\u2028', body);
        Assert.DoesNotContain('\u202E', body);
        Assert.DoesNotContain('\u200B', body);
    }

    [Theory]
    [InlineData("Comptable 6٣9٣9٣0٣0٣0٣0٣0٣0")]
    [InlineData("Comptable\u2028\u2028Votre compte est bloqué")]
    public void A_hostile_title_once_read_by_the_night(string title)
    {
        var clean = SourceText.Clean(PostingText.Scrub(title), 150) ?? "";

        Assert.DoesNotContain("699000000", EmployerTexts.Title(clean), StringComparison.Ordinal);
        Assert.DoesNotContain('\u2028', clean);
    }
}