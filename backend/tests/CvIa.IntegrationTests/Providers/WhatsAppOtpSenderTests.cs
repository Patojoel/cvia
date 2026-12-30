using System.Net;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Identity.Options;
using CvIa.Infrastructure.Identity.Providers;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CvIa.IntegrationTests.Providers;

/// <summary>UC-111 : ce qui part chez Meta, ce qui est refusé et ce que le journal retient. Meta est simulé, sans réseau.</summary>
public sealed class WhatsAppOtpSenderTests : IDisposable
{
    private const string Token = "EAAG-jeton-de-test-jamais-reel";
    private const string Number = "612345678";
    private const string Code = "483920";

    private readonly FakeMeta _meta = new();
    private readonly CapturedLogs _logs = new();
    private readonly ServiceProvider _services;

    public WhatsAppOtpSenderTests()
    {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_logs));
        services.AddOptions<OtpOptions>().Configure(options =>
        {
            options.Sender = "WhatsApp";
            options.WhatsApp = new WhatsAppOtpOptions
            {
                PhoneNumberId = "104567890123456",
                AccessToken = Token,
                ApiVersion = "v23.0",
                TemplateName = "code_cvia",
            };
        });
        // Le vrai enregistrement, dont seul le transport est remplacé.
        WhatsAppOtpSender.AddClient(services);
        services.AddHttpClient(WhatsAppOtpSender.ClientName).ConfigurePrimaryHttpMessageHandler(() => _meta);
        services.AddSingleton<WhatsAppOtpSender>();
        _services = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _services.Dispose();
        _meta.Dispose();
        _logs.Dispose();
    }

    [Fact]
    public async Task R1_the_code_leaves_as_an_authentication_template_with_the_code_in_the_body_and_in_the_copy_button()
    {
        await Send();

        var request = Assert.Single(_meta.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://graph.facebook.com/v23.0/104567890123456/messages", request.Url.AbsoluteUri);
        Assert.Equal($"Bearer {Token}", request.Authorization);
        Assert.Equal(
            """{"messaging_product":"whatsapp","recipient_type":"individual","to":"237612345678","type":"template","template":{"name":"code_cvia","language":{"code":"fr"},"components":[{"type":"body","parameters":[{"type":"text","text":"483920"}]},{"type":"button","sub_type":"url","index":"0","parameters":[{"type":"text","text":"483920"}]}]}}""",
            request.Body);
    }

    [Fact]
    public async Task R1_an_English_speaker_gets_the_English_template()
    {
        await Send(UiLanguage.En);

        using var body = JsonDocument.Parse(Assert.Single(_meta.Requests).Body);
        Assert.Equal("en_US", body.RootElement.GetProperty("template").GetProperty("language").GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_channel_that_is_not_WhatsApp_is_refused_and_never_sent_another_way()
    {
        await Assert.ThrowsAsync<OtpChannelUnavailable>(() => Send(channel: OtpChannel.Sms));

        Assert.Empty(_meta.Requests);
    }

    [Theory]
    [InlineData(401, """{"error":{"message":"Invalid OAuth access token","code":190}}""", 190, LogLevel.Error)]
    [InlineData(403, """{"error":{"code":10}}""", 10, LogLevel.Error)]
    [InlineData(400, """{"error":{"code":190}}""", 190, LogLevel.Error)]
    [InlineData(404, """{"error":{"message":"Template name does not exist","code":132001}}""", 132001, LogLevel.Error)]
    [InlineData(429, """{"error":{"code":130429}}""", 130429, LogLevel.Error)]
    [InlineData(400, """{"error":{"code":131042}}""", 131042, LogLevel.Error)]
    [InlineData(400, """{"error":{"code":131048}}""", 131048, LogLevel.Error)]
    [InlineData(400, """{"error":{"code":131031}}""", 131031, LogLevel.Error)]
    [InlineData(400, """{"error":{"code":131045}}""", 131045, LogLevel.Error)]
    [InlineData(400, """{"error":{"code":133010}}""", 133010, LogLevel.Error)]
    [InlineData(400, """{"error":{"code":368}}""", 368, LogLevel.Error)]
    [InlineData(400, """{"error":{"code":80007}}""", 80007, LogLevel.Error)]
    [InlineData(400, """{"error":{"message":"Recipient 237612345678 not on WhatsApp","code":131026}}""", 131026, LogLevel.Warning)]
    [InlineData(400, """{"error":{"code":130497}}""", 130497, LogLevel.Error)]
    [InlineData(200, """{"error":{"code":131000}}""", 131000, LogLevel.Warning)]
    [InlineData(302, "", null, LogLevel.Warning)]
    [InlineData(400, "<html>237612345678 483920</html>", null, LogLevel.Warning)]
    public async Task R3_R5_a_certain_refusal_fails_the_delivery_and_only_the_two_numbers_are_logged(
        int status, string answer, int? metaCode, LogLevel level)
    {
        _meta.Answer = _ => FakeMeta.Reply((HttpStatusCode)status, answer);

        var failure = await Assert.ThrowsAsync<OtpDeliveryFailed>(() => Send());

        Assert.Equal("OTP_DELIVERY_FAILED", failure.Code);
        var entry = Assert.Single(Ours());
        Assert.Equal(level, entry.Level);
        Assert.Contains($"Status={status}", entry.Text, StringComparison.Ordinal);
        Assert.Contains($"MetaCode={metaCode} ", entry.Text, StringComparison.Ordinal);
        AssertNothingSensitiveWasLogged();
        Assert.Single(_meta.Requests);
    }

    [Theory]
    [InlineData(HttpRequestError.NameResolutionError)]
    [InlineData(HttpRequestError.ConnectionError)]
    [InlineData(HttpRequestError.SecureConnectionError)]
    public async Task R3_a_connection_that_was_never_made_fails_the_delivery(HttpRequestError reason)
    {
        _meta.Answer = _ => throw new HttpRequestException(reason, $"Injoignable pour {Number} avec {Token}");

        await Assert.ThrowsAsync<OtpDeliveryFailed>(() => Send());

        Assert.Single(_meta.Requests);
        Assert.Equal(LogLevel.Warning, Assert.Single(Ours()).Level);
        AssertNothingSensitiveWasLogged();
    }

    /// <summary>Le message est peut-être parti : le code doit rester valable et compter, sans second essai.</summary>
    [Theory]
    [InlineData(500, "<html>237612345678 483920</html>")]
    [InlineData(502, "")]
    [InlineData(500, """{"error":{"code":131000}}""")]
    [InlineData(503, """{"error":{"message":"Service temporairement indisponible","code":2}}""")]
    [InlineData(408, "")]
    [InlineData(200, "{}")]
    [InlineData(200, """{"messages":[]}""")]
    [InlineData(200, """{"messages":[{"id":""}]}""")]
    [InlineData(200, "pas du JSON")]
    [InlineData(200, "[1]")]
    public async Task R3_an_answer_that_does_not_say_whether_the_message_left_is_not_a_failure(int status, string answer)
    {
        _meta.Answer = _ => FakeMeta.Reply((HttpStatusCode)status, answer);

        await Send();

        Assert.Single(_meta.Requests);
        Assert.Equal(LogLevel.Warning, Assert.Single(Ours()).Level);
        AssertNothingSensitiveWasLogged();
    }

    [Theory]
    [InlineData(HttpRequestError.ResponseEnded)]
    [InlineData(HttpRequestError.Unknown)]
    public async Task R3_a_connection_cut_during_the_answer_is_not_a_failure(HttpRequestError reason)
    {
        _meta.Answer = _ => throw new HttpRequestException(reason, $"Coupure pour {Number} avec {Token}");

        await Send();

        Assert.Single(_meta.Requests);
        Assert.Equal(LogLevel.Warning, Assert.Single(Ours()).Level);
        AssertNothingSensitiveWasLogged();
    }

    [Fact]
    public async Task R3_Meta_has_five_seconds_to_answer_then_the_message_may_still_arrive()
    {
        _meta.Answer = async cancellationToken =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
            return await FakeMeta.Reply(HttpStatusCode.OK, FakeMeta.Accepted);
        };
        var started = TimeProvider.System.GetTimestamp();

        await Send();

        Assert.InRange(TimeProvider.System.GetElapsedTime(started), TimeSpan.FromSeconds(4.5), TimeSpan.FromSeconds(10));
        Assert.Single(_meta.Requests);
        Assert.Equal(LogLevel.Warning, Assert.Single(Ours()).Level);
        AssertNothingSensitiveWasLogged();
    }

    [Fact]
    public async Task R5_a_delivery_that_works_leaves_no_number_code_or_token_in_any_log_even_at_trace_level()
    {
        await Send();

        Assert.Single(_meta.Requests);
        AssertNothingSensitiveWasLogged();
    }

    /// <summary>Sinon une coupure du client ferait partir des messages facturés qui ne comptent dans aucun plafond.</summary>
    [Fact]
    public async Task A_client_that_hangs_up_during_the_send_does_not_cancel_it()
    {
        using var hangUp = new CancellationTokenSource();
        _meta.Answer = async cancellationToken =>
        {
            await hangUp.CancelAsync();
            await Task.Delay(50, cancellationToken);
            return await FakeMeta.Reply(HttpStatusCode.OK, FakeMeta.Accepted);
        };

        await Send(cancellationToken: hangUp.Token);

        Assert.Single(_meta.Requests);
    }

    [Fact]
    public async Task A_request_already_abandoned_sends_nothing()
    {
        using var abandoned = new CancellationTokenSource();
        await abandoned.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Send(cancellationToken: abandoned.Token));

        Assert.Empty(_meta.Requests);
    }

    private Task Send(UiLanguage language = UiLanguage.Fr, OtpChannel channel = OtpChannel.WhatsApp, CancellationToken? cancellationToken = null) =>
        _services.GetRequiredService<WhatsAppOtpSender>().Send(
            new OtpMessage(PhoneNumber.FromE164("+237" + Number), channel, Code, language),
            cancellationToken ?? TestContext.Current.CancellationToken);

    private IEnumerable<(LogLevel Level, string Category, string Text)> Ours() =>
        _logs.Entries.Where(entry => entry.Category == typeof(WhatsAppOtpSender).FullName);

    private void AssertNothingSensitiveWasLogged()
    {
        Assert.DoesNotContain(Number, _logs.Everything, StringComparison.Ordinal);
        Assert.DoesNotContain(Code, _logs.Everything, StringComparison.Ordinal);
        Assert.DoesNotContain(Token, _logs.Everything, StringComparison.Ordinal);
    }
}