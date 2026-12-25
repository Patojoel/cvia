using CvIa.Infrastructure.Identity.Options;

using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;

using MimeKit;

namespace CvIa.Infrastructure.Identity.Providers;

/// <summary>Envoi SMTP commun aux expéditeurs d'Identity : délai de 5 s, et toute panne devient <see cref="DeliveryFailure"/>.</summary>
internal static class SmtpMailer
{
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(5);

    public static async Task Send(MimeMessage mail, SmtpOptions smtp, CancellationToken cancellationToken)
    {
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

            await client.SendAsync(mail, timeout.Token);
            await Disconnect(client, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DeliveryFailure();
        }
        catch (Exception error) when (error is IOException or System.Net.Sockets.SocketException or TimeoutException or ProtocolException
            or SmtpCommandException or AuthenticationException or ServiceNotConnectedException or ServiceNotAuthenticatedException)
        {
            throw new DeliveryFailure();
        }
    }

    /// <summary>Le message est déjà accepté : une panne à la fermeture ne change rien.</summary>
    private static async Task Disconnect(SmtpClient client, CancellationToken cancellationToken)
    {
        try
        {
            await client.DisconnectAsync(quit: true, cancellationToken);
        }
        catch (Exception error) when (error is OperationCanceledException or IOException or System.Net.Sockets.SocketException or TimeoutException
            or ProtocolException or SmtpCommandException or ServiceNotConnectedException)
        {
        }
    }

    /// <summary>Le serveur n'a pas pris le message ; l'expéditeur la traduit en erreur métier.</summary>
    public sealed class DeliveryFailure : Exception;
}