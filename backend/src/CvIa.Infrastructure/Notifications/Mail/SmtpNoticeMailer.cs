using System.Globalization;
using System.Resources;

using CvIa.Application.JobAlerts.Queries.ListMyJobAlerts;
using CvIa.Application.Notifications.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.JobApplications;
using CvIa.Infrastructure.Shared.Email;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using MimeKit;

namespace CvIa.Infrastructure.Notifications.Mail;

/// <summary>
/// UC-103 et UC-104 : l'e-mail du jour, en texte simple. Un titre d'annonce est un texte de tiers : sans numéro, adresse ni lien. Le seul lien
/// est celui de l'application.
/// </summary>
internal sealed partial class SmtpNoticeMailer(IOptions<SmtpOptions> options, ILogger<SmtpNoticeMailer> logger) : INoticeMailer
{
    private const string DayFormat = "d MMMM yyyy";

    private static readonly ResourceManager Texts = new("CvIa.Infrastructure.Notifications.Resources.NoticeMessages", typeof(SmtpNoticeMailer).Assembly);

    public async Task<bool> Send(NoticeEmail email, CancellationToken cancellationToken)
    {
        var smtp = options.Value;
        try
        {
            await SmtpMailer.Send(Build(email, smtp), smtp, logger, cancellationToken);
            return true;
        }
        catch (SmtpMailer.DeliveryFailure)
        {
            LogFailed(logger);
            return false;
        }
    }

    internal static MimeMessage Build(NoticeEmail email, SmtpOptions smtp)
    {
        var culture = CultureInfo.GetCultureInfo(email.Language == "en" ? "en" : "fr");
        string Text(string key) => Texts.GetString(key, culture)!;

        List<string> body = [Text("Hello"), ""];
        if (email.Deadlines.Count > 0)
        {
            body.Add(Text("Deadlines"));
            body.AddRange(email.Deadlines.Select(offer =>
                "- " + string.Format(culture, Text("DeadlineLine"), NameOf(offer.Title, offer.Company), offer.Deadline.ToString(DayFormat, culture))));
            body.Add("");
        }

        if (email.Offers.Count > 0)
        {
            body.Add(Text("Offers"));
            body.AddRange(email.Offers.Select(offer => "- " + LineOf(offer)));
            body.Add("");
        }

        if (email.Others.Offers > 0)
        {
            var credits = string.Format(culture, Text(email.Others.Credits > 1 ? "Credits" : "Credit"), email.Others.Credits);
            body.Add(string.Format(culture, Text(email.Others.Offers > 1 ? "Others" : "Other"), email.Others.Offers, credits));
            body.Add("");
        }

        body.AddRange([Text("Open"), email.Link, "", Text("Stop")]);

        var mail = new MimeMessage();
        mail.From.Add(MailboxAddress.Parse(smtp.From));
        mail.To.Add(new MailboxAddress("", email.Address));
        mail.Subject = Text(email.Offers.Count > 0 ? "OffersSubject" : "DeadlinesSubject");
        mail.Body = new TextPart("plain") { Text = string.Join('\n', body) };
        return mail;
    }

    private static string LineOf(AlertOfferReadModel offer) =>
        NameOf(offer.Title, offer.Company) + (offer.Location.Length > 0 ? $" ({LineOf(offer.Location)})" : "");

    private static string NameOf(string title, string company) =>
        string.Join(", ", new[] { LineOf(title), LineOf(company) }.Where(part => part.Length > 0));

    // Sur une seule ligne : le texte d'une annonce ne doit pas pouvoir écrire un paragraphe dans notre e-mail.
    private static string LineOf(string text) => EmployerTexts.Title(ApplicationRules.OneLine(text));

    [LoggerMessage(Level = LogLevel.Warning, Message = "E-mail du jour non pris par le serveur")]
    private static partial void LogFailed(ILogger logger);
}