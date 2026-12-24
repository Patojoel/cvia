using System.Globalization;
using System.Resources;

using CvIa.Application.JobApplications.Ports;
using CvIa.Domain.JobApplications.Errors;
using CvIa.Infrastructure.Identity.Options;
using CvIa.Infrastructure.Identity.Providers;

using Microsoft.Extensions.Options;

using MimeKit;

namespace CvIa.Infrastructure.JobApplications.Mailing;

/// <summary>
/// UC-090 : l'e-mail part de l'adresse de CV IA, au nom du candidat « via CV IA » (R9) ; la réponse arrive au candidat. Texte seul, un
/// destinataire, une ligne de bas de message ajoutée ici : elle ne se retire pas, et n'a pas le « -- » d'une signature que certaines
/// messageries replient.
/// </summary>
internal sealed class SmtpApplicationMailer(IOptions<SmtpOptions> options) : IApplicationMailer
{
    private const int MaxSenderName = 60;

    /// <summary>Un CV et une lettre en PDF sur un serveur lent.</summary>
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(25);

    private static readonly ResourceManager Texts =
        new("CvIa.Infrastructure.JobApplications.Resources.ApplicationMessages", typeof(SmtpApplicationMailer).Assembly);

    public async Task Send(ApplicationMail mail, CancellationToken cancellationToken)
    {
        var smtp = options.Value;
        try
        {
            await SmtpMailer.Send(Build(mail, smtp.From), smtp, cancellationToken, SendTimeout);
        }
        catch (SmtpMailer.DeliveryFailure failure) when (!failure.MayHaveLeft)
        {
            throw new ApplicationNotSent();
        }
    }

    internal static MimeMessage Build(ApplicationMail mail, string from)
    {
        var culture = CultureInfo.GetCultureInfo(mail.IsEnglish ? "en" : "fr");
        var name = SenderName(mail.SenderName, culture);
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(
            string.Format(culture, Texts.GetString("Sender", culture)!, name), MailboxAddress.Parse(from).Address));
        message.ReplyTo.Add(new MailboxAddress(name, mail.ReplyTo));
        message.To.Add(new MailboxAddress("", mail.To));
        message.Subject = mail.Subject;

        var body = new BodyBuilder
        {
            TextBody = $"{mail.Body}\n\n{string.Format(culture, Texts.GetString("Footer", culture)!, name, mail.ReplyTo)}",
        };
        foreach (var attachment in mail.Attachments)
        {
            body.Attachments.Add(attachment.FileName, attachment.Content, ContentType.Parse(attachment.ContentType));
        }

        message.Body = body.ToMessageBody();
        return message;
    }

    /// <summary>Le nom écrit sur le CV : lettres, espaces, points, apostrophes et traits d'union seulement (ni adresse, ni lien).</summary>
    private static string SenderName(string fullName, CultureInfo culture)
    {
        var clean = new string(fullName.Where(c => char.IsLetter(c) || c is ' ' or '.' or '\'' or '’' or '-').ToArray()).Trim();
        if (clean.Length == 0)
        {
            return Texts.GetString("NoName", culture)!;
        }

        return clean.Length <= MaxSenderName ? clean : clean[..MaxSenderName].Trim();
    }
}