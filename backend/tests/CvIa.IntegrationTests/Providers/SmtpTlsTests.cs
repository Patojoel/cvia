using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Identity.Providers;
using CvIa.Infrastructure.Shared.Email;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.IntegrationTests.Providers;

/// <summary>Une connexion chiffrée impossible est une panne d'envoi (503), jamais une erreur interne, et rien ne part en clair.</summary>
public sealed class SmtpTlsTests : IDisposable
{
    private readonly CapturedLogs _logs = new();
    private readonly ILoggerFactory _loggers;

    public SmtpTlsTests() => _loggers = LoggerFactory.Create(logging => logging.AddProvider(_logs));

    public void Dispose()
    {
        _loggers.Dispose();
        _logs.Dispose();
    }

    [Theory]
    [InlineData("STARTTLS", "SslHandshakeException")]
    [InlineData("SIZE", "NotSupportedException")]
    public async Task Without_a_trusted_encrypted_connection_nothing_is_sent_and_one_error_line_says_why(string extension, string reason)
    {
        using var server = new RefusingSmtpServer("RIEN", "", extension);

        await Assert.ThrowsAsync<EmailDeliveryFailed>(() => Sender(server.Port, useTls: true).Send(
            new EmailConfirmationMessage("awa@example.test", "https://cvia.test/confirm/jeton", UiLanguage.Fr), TestContext.Current.CancellationToken));

        var entry = Assert.Single(_logs.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains(reason, entry.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(server.Received, line => line.StartsWith("AUTH", StringComparison.OrdinalIgnoreCase) || line.StartsWith("MAIL", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>« awa » avec un a pleine chasse, que la norme interdit : l'erreur de MailKit cite l'adresse, le journal ne garde que son type.</summary>
    [Fact]
    public async Task An_address_the_server_cannot_carry_is_a_delivery_failure_and_is_not_written_in_the_logs()
    {
        const string address = "\uff41wa@example.test";
        using var server = new RefusingSmtpServer("RIEN", "", "SMTPUTF8");

        await Assert.ThrowsAsync<EmailDeliveryFailed>(() => Sender(server.Port, useTls: false).Send(
            new EmailConfirmationMessage(address, "https://cvia.test/confirm/jeton", UiLanguage.Fr), TestContext.Current.CancellationToken));

        Assert.Contains("SmtpUtf8AddressException", Assert.Single(_logs.Entries).Text, StringComparison.Ordinal);
        Assert.DoesNotContain("example.test", _logs.Everything, StringComparison.Ordinal);
    }

    /// <summary>Let's Encrypt ne répond plus à la question « révoqué ? » que par une liste, que macOS ne lit pas : ne pas savoir ne bloque pas l'envoi.</summary>
    [Theory]
    [InlineData(SslPolicyErrors.None, new X509ChainStatusFlags[0], true)]
    [InlineData(SslPolicyErrors.RemoteCertificateChainErrors, new[] { X509ChainStatusFlags.RevocationStatusUnknown }, true)]
    [InlineData(SslPolicyErrors.RemoteCertificateChainErrors, new[] { X509ChainStatusFlags.RevocationStatusUnknown, X509ChainStatusFlags.OfflineRevocation }, true)]
    [InlineData(SslPolicyErrors.RemoteCertificateChainErrors, new[] { X509ChainStatusFlags.Revoked }, false)]
    [InlineData(SslPolicyErrors.RemoteCertificateChainErrors, new[] { X509ChainStatusFlags.RevocationStatusUnknown, X509ChainStatusFlags.UntrustedRoot }, false)]
    [InlineData(SslPolicyErrors.RemoteCertificateChainErrors, new[] { X509ChainStatusFlags.RevocationStatusUnknown | X509ChainStatusFlags.NotTimeValid }, false)]
    [InlineData(SslPolicyErrors.RemoteCertificateChainErrors, new X509ChainStatusFlags[0], false)]
    [InlineData(SslPolicyErrors.RemoteCertificateNameMismatch, new[] { X509ChainStatusFlags.RevocationStatusUnknown }, false)]
    [InlineData(SslPolicyErrors.RemoteCertificateChainErrors | SslPolicyErrors.RemoteCertificateNameMismatch, new[] { X509ChainStatusFlags.RevocationStatusUnknown }, false)]
    [InlineData(SslPolicyErrors.RemoteCertificateNotAvailable, new X509ChainStatusFlags[0], false)]
    public void Only_an_unknown_revocation_is_forgiven(SslPolicyErrors errors, X509ChainStatusFlags[] chain, bool trusted) =>
        Assert.Equal(trusted, SmtpMailer.IsTrusted(errors, chain));

    private SmtpEmailSender Sender(int port, bool useTls) => new(
        Options.Create(new SmtpOptions { Host = "127.0.0.1", Port = port, UseTls = useTls, From = "CV IA <no-reply@cvia.local>", Username = "relais", Password = "mot-de-passe" }),
        _loggers.CreateLogger<SmtpEmailSender>());
}