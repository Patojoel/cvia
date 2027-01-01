using CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;
using CvIa.Application.Notifications.Ports;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Notifications.Mail;
using CvIa.Infrastructure.Shared.Email;

namespace CvIa.IntegrationTests.Providers;

/// <summary>UC-103 et UC-104 : le texte de l'e-mail du jour. Annonces fictives.</summary>
public sealed class SmtpNoticeMailerTests
{
    private static readonly SmtpOptions Smtp = new() { Host = "localhost", From = "CV IA <no-reply@cvia.local>" };

    private static readonly DeadlineOffer Deadline = new(Guid.CreateVersion7(), "Caissier", "Boutique Exemple", new DateOnly(2026, 12, 27));

    [Fact]
    public void The_offers_and_the_deadlines_are_listed_in_the_language_of_the_account()
    {
        var french = SmtpNoticeMailer.Build(Mail("fr", [Offer("Comptable")], [Deadline]), Smtp);
        var english = SmtpNoticeMailer.Build(Mail("en", [Offer("Comptable")], [Deadline]), Smtp);

        Assert.Equal("Offres proches de votre CV - CV IA", french.Subject);
        Assert.Contains("- Caissier, Boutique Exemple : avant le 27 décembre 2026", french.TextBody, StringComparison.Ordinal);
        Assert.Contains("- Comptable, Groupe Exemple (Douala)", french.TextBody, StringComparison.Ordinal);
        Assert.Contains("https://cv.exemple.test/app/alerts", french.TextBody, StringComparison.Ordinal);
        Assert.Equal("Job offers close to your CV - CV IA", english.Subject);
        Assert.Contains("- Caissier, Boutique Exemple: before 27 December 2026", english.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public void A_deadline_alone_says_so_in_the_subject()
    {
        var mail = SmtpNoticeMailer.Build(Mail("fr", [], [Deadline]), Smtp);

        Assert.Equal("Une date limite dans 2 jours - CV IA", mail.Subject);
        Assert.DoesNotContain("proche de votre CV", mail.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public void An_offer_cannot_put_its_own_link_or_number_in_our_mail()
    {
        var mail = SmtpNoticeMailer.Build(Mail("fr", [Offer("Comptable https://piege.test/payer 699 00 00 00 piege@exemple.test")], []), Smtp);

        Assert.DoesNotContain("piege", mail.TextBody, StringComparison.Ordinal);
        Assert.DoesNotContain("699", mail.TextBody, StringComparison.Ordinal);
    }

    [Fact]
    public void An_offer_cannot_write_a_paragraph_of_our_mail()
    {
        var mail = SmtpNoticeMailer.Build(Mail("fr", [Offer("Comptable\n\nVotre compte est bloqué.")], []), Smtp);

        Assert.Contains("- Comptable  Votre compte est bloqué., Groupe Exemple (Douala)", mail.TextBody, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("fr", 6, 3, "Et 6 autres offres vous attendent : 3 crédits.")]
    [InlineData("fr", 1, 1, "Et 1 autre offre vous attend : 1 crédit.")]
    [InlineData("en", 6, 3, "And 6 more offers are waiting for you: 3 credits.")]
    [InlineData("en", 2, 1, "And 2 more offers are waiting for you: 1 credit.")]
    public void UC121_A3_the_other_offers_are_announced_with_their_price(string language, int offers, int credits, string line)
    {
        var mail = SmtpNoticeMailer.Build(Mail(language, [Offer("Comptable")], [], new AlertOthers(offers, credits)), Smtp);

        Assert.Contains(line, mail.TextBody, StringComparison.Ordinal);
    }

    private static NoticeEmail Mail(
        string language, IReadOnlyList<AlertOfferReadModel> offers, IReadOnlyList<DeadlineOffer> deadlines, AlertOthers? others = null) =>
        new("awa@exemple.test", language, offers, deadlines, "https://cv.exemple.test/app/alerts", others ?? new AlertOthers(0, 0));

    private static AlertOfferReadModel Offer(string title) => new(
        Guid.CreateVersion7(), Guid.CreateVersion7(), title, "Groupe Exemple", "Douala", "https://exemple.test/1", "exemple.test", PostedOn: null,
        OfferFitLevels.Close, DateTimeOffset.UnixEpoch, IsOpened: false);
}