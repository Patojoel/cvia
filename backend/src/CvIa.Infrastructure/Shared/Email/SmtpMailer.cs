using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;

using Microsoft.Extensions.Logging;

using MimeKit;

namespace CvIa.Infrastructure.Shared.Email;

/// <summary>Envoi SMTP commun à tous les expéditeurs : délai de 10 s, et toute panne devient <see cref="DeliveryFailure"/>.</summary>
internal static partial class SmtpMailer
{
    /// <summary>La première connexion chiffrée cherche si le certificat est révoqué : de 4 à 7 s vues avec Brevo depuis un poste de développement.</summary>
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(10);

    private const X509ChainStatusFlags RevocationUnknown = X509ChainStatusFlags.RevocationStatusUnknown | X509ChainStatusFlags.OfflineRevocation;

    public static async Task Send(MimeMessage mail, SmtpOptions smtp, ILogger logger, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(SendTimeout);

        try
        {
            using var client = new SmtpClient
            {
                Timeout = (int)SendTimeout.TotalMilliseconds,
                ServerCertificateValidationCallback = (_, _, chain, errors) => IsTrusted(errors, chain?.ChainStatus.Select(s => s.Status).ToArray() ?? []),
            };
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
            if (error is SmtpCommandException or AuthenticationException)
            {
                LogRefusalOf(error, logger);
            }

            throw new DeliveryFailure();
        }
        // Certificat refusé, serveur sans STARTTLS ou sans identification, adresse que le serveur ne sait pas porter : le message n'est pas parti.
        // Le type seulement : le message de l'exception peut citer l'adresse.
        catch (Exception error) when (error is SslHandshakeException or NotSupportedException or SmtpUtf8AddressException)
        {
            LogImpossible(logger, error.GetType().Name);
            throw new DeliveryFailure();
        }
    }

    /// <summary>
    /// Comme un navigateur : un certificat révoqué, périmé, d'une autorité inconnue ou d'un autre nom est refusé ; ne pas réussir à savoir s'il est
    /// révoqué ne bloque pas l'envoi. macOS ne le sait jamais pour Let's Encrypt, l'autorité de Brevo.
    /// </summary>
    internal static bool IsTrusted(SslPolicyErrors errors, X509ChainStatusFlags[] chain) =>
        errors == SslPolicyErrors.None
        || (errors == SslPolicyErrors.RemoteCertificateChainErrors
            && chain.Length > 0
            && chain.All(status => (status & RevocationUnknown) != 0 && (status & ~RevocationUnknown) == 0));

    /// <summary>
    /// Les codes seulement : le texte du serveur, et le message de l'exception qui le reprend, peuvent citer une adresse ou l'identifiant.
    /// </summary>
    private static void LogRefusalOf(Exception error, ILogger logger)
    {
        var reply = error as SmtpCommandException ?? error.InnerException as SmtpCommandException;
        var enhanced = reply is null ? "" : EnhancedStatus().Match(reply.Message).Value;
        LogRefused(logger, (int?)reply?.StatusCode, enhanced);
    }

    [GeneratedRegex(@"^[245]\.\d{1,3}\.\d{1,3}")]
    private static partial Regex EnhancedStatus();

    [LoggerMessage(Level = LogLevel.Error, Message = "SMTP : envoi refusé par le serveur, code {Status}, code étendu {EnhancedStatus} ")]
    private static partial void LogRefused(ILogger logger, int? status, string enhancedStatus);

    [LoggerMessage(Level = LogLevel.Error, Message = "SMTP : envoi impossible, connexion non sûre ou non prise en charge ({ErrorType})")]
    private static partial void LogImpossible(ILogger logger, string errorType);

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