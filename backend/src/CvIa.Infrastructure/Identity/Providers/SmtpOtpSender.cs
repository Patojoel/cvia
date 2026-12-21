using System.Globalization;
using System.Resources;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Identity.Options;

using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;

using Microsoft.Extensions.Options;

using MimeKit;

namespace CvIa.Infrastructure.Identity.Providers;

/// <summary>
/// Simule l'envoi du SMS ou du message WhatsApp par un e-mail vers <c>&lt;E164&gt;@sms.cvia.local</c> (Mailpit en local).
/// Toute panne d'envoi devient <see cref="OtpDeliveryFailed"/>.
/// </summary>
internal sealed class SmtpOtpSender(IOptions<SmtpOptions> options) : IOtpSender
{
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(5);
    private static readonly ResourceManager Texts = new("CvIa.Infrastructure.Identity.Resources.OtpMessages", typeof(SmtpOtpSender).Assembly);

    public async Task Send(OtpMessage message, CancellationToken cancellationToken)
    {
        var smtp = options.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(SendTimeout);

        try
        {
            using var client = new SmtpClient { Timeout = (int)SendTimeout.TotalMilliseconds };
            await client.ConnectAsync(smtp.Host, smtp.Port, smtp.UseTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None, timeout.Token);
            if (!string.IsNullOrEmpty(smtp.Username))
            {
                await client.AuthenticateAsync(smtp.Username, smtp.Password ?? "", timeout.Token);
            }

            await client.SendAsync(Build(message, smtp), timeout.Token);
            await client.DisconnectAsync(quit: true, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OtpDeliveryFailed();
        }
        catch (Exception error) when (error is IOException or System.Net.Sockets.SocketException or TimeoutException or ProtocolException
            or SmtpCommandException or AuthenticationException or ServiceNotConnectedException or ServiceNotAuthenticatedException)
        {
            throw new OtpDeliveryFailed();
        }
    }

    private static MimeMessage Build(OtpMessage message, SmtpOptions smtp)
    {
        var culture = CultureInfo.GetCultureInfo(message.Language == UiLanguage.En ? "en" : "fr");
        var body = string.Format(culture, Texts.GetString("Body", culture)!, message.Code);

        var mail = new MimeMessage();
        mail.From.Add(MailboxAddress.Parse(smtp.From));
        mail.To.Add(new MailboxAddress("", $"{message.Phone.Value}@sms.cvia.local"));
        mail.Subject = message.Channel == OtpChannel.WhatsApp ? "[WhatsApp] CV IA" : "[SMS] CV IA";
        mail.Body = new TextPart("plain") { Text = body };
        return mail;
    }
}