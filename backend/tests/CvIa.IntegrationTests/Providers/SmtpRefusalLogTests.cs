using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Identity.Options;
using CvIa.Infrastructure.Identity.Providers;
using CvIa.Infrastructure.Shared.Email;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.IntegrationTests.Providers;

/// <summary>Un refus du serveur d'e-mail se voit au journal par ses codes, jamais par son texte.</summary>
public sealed class SmtpRefusalLogTests : IDisposable
{
    private const string Address = "awa@example.test";
    private const string Link = "https://cvia.test/confirm/jeton-secret";
    private const string Login = "relais-login-secret";

    private readonly CapturedLogs _logs = new();
    private readonly ILoggerFactory _loggers;

    public SmtpRefusalLogTests() => _loggers = LoggerFactory.Create(logging => logging.AddProvider(_logs));

    public void Dispose()
    {
        _loggers.Dispose();
        _logs.Dispose();
    }

    [Theory]
    [InlineData("AUTH", "535 5.7.8 Username and Password not accepted for relais-login-secret", 535, "5.7.8")]
    [InlineData("RCPT", "550 5.1.1 <awa@example.test> mailbox unavailable", 550, "5.1.1")]
    [InlineData("MAIL", "554 <awa@example.test> refused", 554, "")]
    public async Task A_refusal_is_one_error_line_with_the_SMTP_codes_and_nothing_personal(string command, string refusal, int status, string extended)
    {
        using var server = new RefusingSmtpServer(command, refusal);

        await Assert.ThrowsAsync<EmailDeliveryFailed>(() => Sender(server.Port).Send(
            new EmailConfirmationMessage(Address, Link, UiLanguage.Fr), TestContext.Current.CancellationToken));

        var entry = Assert.Single(_logs.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Contains($"Status={status} ", entry.Text, StringComparison.Ordinal);
        Assert.Contains($"EnhancedStatus={extended} ", entry.Text, StringComparison.Ordinal);
        foreach (var secret in new[] { Address, Link, Login, "mailbox", "not accepted", "mot-de-passe" })
        {
            Assert.DoesNotContain(secret, _logs.Everything, StringComparison.Ordinal);
        }
    }

    private SmtpEmailSender Sender(int port) => new(
        Options.Create(new SmtpOptions { Host = "127.0.0.1", Port = port, From = "CV IA <no-reply@cvia.local>", Username = Login, Password = "mot-de-passe" }),
        _loggers.CreateLogger<SmtpEmailSender>());
}