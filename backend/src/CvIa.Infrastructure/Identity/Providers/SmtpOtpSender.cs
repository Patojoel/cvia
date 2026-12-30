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

/// <summary>
/// Simule l'envoi du SMS ou du message WhatsApp par un e-mail vers <c>&lt;E164&gt;@sms.cvia.local</c> (Mailpit en local).
/// Toute panne d'envoi devient <see cref="OtpDeliveryFailed"/>.
/// </summary>
internal sealed class SmtpOtpSender(IOptions<SmtpOptions> options, ILogger<SmtpOtpSender> logger) : IOtpSender
{
    private static readonly ResourceManager Texts = new("CvIa.Infrastructure.Identity.Resources.OtpMessages", typeof(SmtpOtpSender).Assembly);

    public async Task Send(OtpMessage message, CancellationToken cancellationToken)
    {
        var smtp = options.Value;
        try
        {
            await SmtpMailer.Send(Build(message, smtp), smtp, logger, cancellationToken);
        }
        catch (SmtpMailer.DeliveryFailure)
        {
            throw new OtpDeliveryFailed();
        }
    }

    private static MimeMessage Build(OtpMessage message, SmtpOptions smtp)
    {
        var culture = CultureInfo.GetCultureInfo(message.Language == UiLanguage.En ? "en" : "fr");
        var body = string.Format(culture, Texts.GetString(message.Purpose == OneTimeCodePurpose.DeleteAccount ? "DeletionBody" : "Body", culture)!, message.Code);

        var mail = new MimeMessage();
        mail.From.Add(MailboxAddress.Parse(smtp.From));
        mail.To.Add(new MailboxAddress("", $"{message.Phone.Value}@sms.cvia.local"));
        mail.Subject = message.Channel == OtpChannel.WhatsApp ? "[WhatsApp] CV IA" : "[SMS] CV IA";
        mail.Body = new TextPart("plain") { Text = body };
        return mail;
    }
}