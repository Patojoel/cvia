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

public sealed class SmtpOtpSenderTests(MailpitFixture mailpit) : IClassFixture<MailpitFixture>
{
    [Fact]
    public async Task Sends_the_code_in_French_as_a_mail_to_the_E164_address_with_the_SMS_subject()
    {
        var phone = RandomPhone();

        await Sender(mailpit.MappedSmtpPort).Send(new OtpMessage(phone, OtpChannel.Sms, "483920", UiLanguage.Fr), TestContext.Current.CancellationToken);

        var mail = await mailpit.FindMailTo($"{phone.Value}@sms.cvia.local", TestContext.Current.CancellationToken);
        Assert.NotNull(mail);
        Assert.Equal("[SMS] CV IA", mail.Subject);
        Assert.Contains("Votre code CV IA : 483920", mail.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sends_the_code_in_English_when_the_visitor_chose_English()
    {
        var phone = RandomPhone();

        await Sender(mailpit.MappedSmtpPort).Send(new OtpMessage(phone, OtpChannel.Sms, "112233", UiLanguage.En), TestContext.Current.CancellationToken);

        var mail = await mailpit.FindMailTo($"{phone.Value}@sms.cvia.local", TestContext.Current.CancellationToken);
        Assert.NotNull(mail);
        Assert.Contains("Your CV IA code: 112233", mail.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_WhatsApp_channel_has_its_own_subject()
    {
        var phone = RandomPhone();

        await Sender(mailpit.MappedSmtpPort).Send(new OtpMessage(phone, OtpChannel.WhatsApp, "555666", UiLanguage.Fr), TestContext.Current.CancellationToken);

        var mail = await mailpit.FindMailTo($"{phone.Value}@sms.cvia.local", TestContext.Current.CancellationToken);
        Assert.Equal("[WhatsApp] CV IA", mail?.Subject);
    }

    [Fact]
    public async Task A_server_that_refuses_the_connection_gives_OtpDeliveryFailed()
    {
        var closedPort = FreePort();

        var failure = await Assert.ThrowsAsync<OtpDeliveryFailed>(() =>
            Sender(closedPort).Send(new OtpMessage(RandomPhone(), OtpChannel.Sms, "123456", UiLanguage.Fr), TestContext.Current.CancellationToken));

        Assert.Equal("OTP_DELIVERY_FAILED", failure.Code);
    }

    [Fact]
    public async Task A_server_that_never_answers_gives_OtpDeliveryFailed_after_about_ten_seconds()
    {
        using var silent = new TcpListener(IPAddress.Loopback, 0);
        silent.Start();
        var port = ((IPEndPoint)silent.LocalEndpoint).Port;
        var started = DateTime.UtcNow;

        await Assert.ThrowsAsync<OtpDeliveryFailed>(() =>
            Sender(port).Send(new OtpMessage(RandomPhone(), OtpChannel.Sms, "123456", UiLanguage.Fr), TestContext.Current.CancellationToken));

        Assert.InRange(DateTime.UtcNow - started, TimeSpan.FromSeconds(9), TimeSpan.FromSeconds(14));
    }

    [Fact]
    public async Task A_cancelled_request_is_not_reported_as_a_delivery_failure()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Sender(mailpit.MappedSmtpPort).Send(new OtpMessage(RandomPhone(), OtpChannel.Sms, "123456", UiLanguage.Fr), cancelled.Token));
    }

    [Fact]
    public void The_message_never_prints_its_code_or_the_full_number()
    {
        var text = new OtpMessage(PhoneNumber.FromE164("+237612345678"), OtpChannel.Sms, "483920", UiLanguage.Fr).ToString();

        Assert.DoesNotContain("483920", text, StringComparison.Ordinal);
        Assert.DoesNotContain("612345678", text, StringComparison.Ordinal);
    }

    private SmtpOtpSender Sender(int port) => new(Options.Create(new SmtpOptions
    {
        Host = mailpit.SmtpHost,
        Port = port,
        From = "CV IA <no-reply@cvia.local>",
    }), NullLogger<SmtpOtpSender>.Instance);

    private static PhoneNumber RandomPhone() => PhoneNumber.FromE164($"+237{Random.Shared.NextInt64(600_000_000, 699_999_999)}");

    private static int FreePort()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        return ((IPEndPoint)probe.LocalEndpoint).Port;
    }
}