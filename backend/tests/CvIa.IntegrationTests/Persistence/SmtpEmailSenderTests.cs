using System.Net;
using System.Net.Sockets;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Identity.Options;
using CvIa.Infrastructure.Identity.Providers;
using CvIa.Infrastructure.Shared.Email;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CvIa.IntegrationTests.Persistence;

public sealed class SmtpEmailSenderTests(MailpitFixture mailpit) : IClassFixture<MailpitFixture>
{
    [Fact]
    public async Task Sends_the_link_in_French_to_the_address_of_the_account()
    {
        var address = RandomAddress();

        await Sender(mailpit.MappedSmtpPort).Send(
            new EmailConfirmationMessage(address, "http://localhost:5173/email/confirm?token=abc", UiLanguage.Fr), TestContext.Current.CancellationToken);

        var mail = await mailpit.FindMailTo(address, TestContext.Current.CancellationToken);
        Assert.NotNull(mail);
        Assert.Equal("Confirmez votre adresse e-mail - CV IA", mail.Subject);
        Assert.Contains("http://localhost:5173/email/confirm?token=abc", mail.Text, StringComparison.Ordinal);
        Assert.Contains("24 heures", mail.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sends_the_link_in_English_when_the_account_is_in_English()
    {
        var address = RandomAddress();

        await Sender(mailpit.MappedSmtpPort).Send(
            new EmailConfirmationMessage(address, "http://localhost:5173/email/confirm?token=abc", UiLanguage.En), TestContext.Current.CancellationToken);

        var mail = await mailpit.FindMailTo(address, TestContext.Current.CancellationToken);
        Assert.NotNull(mail);
        Assert.Equal("Confirm your email address - CV IA", mail.Subject);
        Assert.Contains("within 24 hours", mail.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_server_that_refuses_the_connection_gives_EmailDeliveryFailed()
    {
        var closedPort = FreePort();

        var failure = await Assert.ThrowsAsync<EmailDeliveryFailed>(() =>
            Sender(closedPort).Send(new EmailConfirmationMessage(RandomAddress(), "http://x/?token=a", UiLanguage.Fr), TestContext.Current.CancellationToken));

        Assert.Equal("EMAIL_DELIVERY_FAILED", failure.Code);
    }

    [Fact]
    public async Task A_cancelled_request_is_not_reported_as_a_delivery_failure()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Sender(mailpit.MappedSmtpPort).Send(new EmailConfirmationMessage(RandomAddress(), "http://x/?token=a", UiLanguage.Fr), cancelled.Token));
    }

    private SmtpEmailSender Sender(int port) => new(Options.Create(new SmtpOptions
    {
        Host = mailpit.SmtpHost,
        Port = port,
        From = "CV IA <no-reply@cvia.local>",
    }), NullLogger<SmtpEmailSender>.Instance);

    private static string RandomAddress() => $"awa{Guid.NewGuid():N}@mail.cm";

    private static int FreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }
}