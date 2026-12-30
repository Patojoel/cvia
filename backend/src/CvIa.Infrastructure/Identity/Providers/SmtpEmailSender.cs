using System.Globalization;
using System.Resources;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Identity.Options;
using CvIa.Infrastructure.Shared.Email;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using MimeKit;

namespace CvIa.Infrastructure.Identity.Providers;

/// <summary>Envoie l'e-mail de confirmation par SMTP (Mailpit en local), dans la langue du compte. Toute panne devient <see cref="EmailDeliveryFailed"/>.</summary>
internal sealed class SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private static readonly ResourceManager Texts = new("CvIa.Infrastructure.Identity.Resources.EmailMessages", typeof(SmtpEmailSender).Assembly);

    public async Task Send(EmailConfirmationMessage message, CancellationToken cancellationToken)
    {
        var smtp = options.Value;
        try
        {
            await SmtpMailer.Send(Build(message, smtp), smtp, logger, cancellationToken);
        }
        catch (SmtpMailer.DeliveryFailure)
        {
            throw new EmailDeliveryFailed();
        }
    }

    private static MimeMessage Build(EmailConfirmationMessage message, SmtpOptions smtp)
    {
        var culture = CultureInfo.GetCultureInfo(message.Language == UiLanguage.En ? "en" : "fr");
        var mail = new MimeMessage();
        mail.From.Add(MailboxAddress.Parse(smtp.From));
        mail.To.Add(new MailboxAddress("", message.Address));
        mail.Subject = Texts.GetString("Subject", culture)!;
        mail.Body = new TextPart("plain") { Text = string.Format(culture, Texts.GetString("Body", culture)!, message.Link) };
        return mail;
    }
}