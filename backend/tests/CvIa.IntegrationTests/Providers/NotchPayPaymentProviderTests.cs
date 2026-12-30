using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using CvIa.Application.Billing.Ports;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Billing.Payments;

using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

namespace CvIa.IntegrationTests.Providers;

/// <summary>UC-023, fournisseur réel : ce qui part chez Notch Pay et ce qu'on conclut de ses réponses, sans réseau.</summary>
public sealed class NotchPayPaymentProviderTests : IDisposable
{
    private const string PublicKey = "pk_test.cle-factice";
    private const string WebhookSecret = "hsk_test.secret-factice";
    private const string Phone = "+237670000000";
    private const string Trx = "trx.test_AbC123";
    private const string EndpointCheck =
        """{"id":"evt_verification_AbC123","type":"verification.test","created":1798374317,"data":{"message":"This is a check of your webhook endpoint"}}""";

    private static readonly Guid PaymentId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000b1");

    private readonly FakeNotchPay _server = new();
    private readonly FakeLogger<NotchPayPaymentProvider> _logger = new();
    private readonly RecordedAlerts _alerts = new();
    private string _environment = "Test";

    public void Dispose() => _server.Dispose();

    // --- Lancer l'encaissement ---

    [Fact]
    public async Task R8_an_encashment_is_initialised_then_charged_on_the_payer_phone()
    {
        _server.Answer(HttpStatusCode.Created, Transaction("pending")).Answer(HttpStatusCode.Accepted, Transaction("processing"));

        var reference = await Collect();

        Assert.Equal(Trx, reference);
        Assert.Equal(
            [("POST", "https://api.notchpay.co/payments"), ("POST", "https://api.notchpay.co/payments/trx.test_AbC123")],
            _server.Calls.Select(c => (c.Method, c.Url)));
        Assert.All(_server.Calls, call => Assert.Equal(PublicKey, call.Authorization));
        Assert.Equal(
            $$"""{"amount":1000,"currency":"XAF","phone":"+237670000000","reference":"{{PaymentId}}","description":"Recharge de credits CV IA"}""",
            _server.Calls[0].Body);
        Assert.Equal("""{"channel":"cm.mtn","data":{"phone":"+237670000000"}}""", _server.Calls[1].Body);
    }

    [Fact]
    public async Task R4_orange_money_is_charged_on_its_own_channel_and_xof_is_accepted()
    {
        _server.Answer(HttpStatusCode.Created, Transaction("pending", currency: "XOF")).Answer(HttpStatusCode.Accepted, "{}");

        await Collect(PaymentMethod.OrangeMoney, "XOF");

        Assert.Contains("\"channel\":\"cm.orange\"", _server.Calls[1].Body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("USD", PaymentMethod.MtnMomo)]
    [InlineData("EUR", PaymentMethod.OrangeMoney)]
    [InlineData("XAF", (PaymentMethod)99)]
    public async Task R14_a_currency_with_decimals_or_an_unknown_method_is_never_sent(string currency, PaymentMethod method)
    {
        await Assert.ThrowsAsync<PaymentUnavailable>(() => Collect(method, currency));

        Assert.Empty(_server.Calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.Redirect)]
    public async Task R14_a_refused_initialisation_means_nothing_can_have_been_charged(HttpStatusCode status)
    {
        _server.Answer(status, Transaction("pending"));

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Collect());

        Assert.Single(_server.Calls);
    }

    [Theory]
    [InlineData("network")]
    [InlineData("timeout")]
    [InlineData("html")]
    [InlineData("empty-object")]
    [InlineData("too-large")]
    public async Task R14_a_lost_or_unreadable_initialisation_means_nothing_can_have_been_charged(string failure)
    {
        Fail(failure);

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Collect());

        Assert.Single(_server.Calls);
    }

    [Fact]
    public async Task R14_a_caller_who_gives_up_during_the_initialisation_charges_nothing()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        _server.Answer(HttpStatusCode.Created, Transaction("pending"));

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Provider().Prepare(Request(), cancelled.Token));
    }

    [Theory]
    [InlineData("merchant")]
    [InlineData("amount")]
    [InlineData("currency")]
    [InlineData("reference")]
    public async Task R9_an_initialisation_that_is_not_ours_is_never_charged(string wrong)
    {
        _server.Answer(HttpStatusCode.Created, Transaction(
            "pending",
            amount: wrong == "amount" ? "100" : "1000",
            currency: wrong == "currency" ? "XOF" : "XAF",
            merchant: wrong == "merchant" ? Guid.CreateVersion7().ToString() : null,
            reference: wrong == "reference" ? "../payments" : Trx));

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Collect());

        Assert.Single(_server.Calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    public async Task R13_a_clear_refusal_of_the_charge_is_an_unavailable_payment(HttpStatusCode status)
    {
        _server.Answer(HttpStatusCode.Created, Transaction("pending")).Answer(status, """{"message":"Invalid CM Mobile Money"}""");

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Collect());
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Redirect)]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task R11_a_charge_that_may_have_reached_the_phone_keeps_the_reference_to_ask_again(HttpStatusCode status)
    {
        _server.Answer(HttpStatusCode.Created, Transaction("pending")).Answer(status, "<html>");

        Assert.Equal(Trx, await Collect());
    }

    [Theory]
    [InlineData("network")]
    [InlineData("timeout")]
    [InlineData("too-large")]
    public async Task R11_a_charge_without_answer_keeps_the_reference_to_ask_again(string failure)
    {
        _server.Answer(HttpStatusCode.Created, Transaction("pending"));
        Fail(failure);

        Assert.Equal(Trx, await Collect());
    }

    [Fact]
    public async Task The_logs_never_hold_the_phone_the_key_or_a_body()
    {
        _server.Answer(HttpStatusCode.Created, Transaction("pending"))
            .Answer(HttpStatusCode.UnprocessableEntity, $$$"""{"errors":{"phone":["{{{Phone}}}"]}}""");

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Collect());

        var line = Assert.Single(_logger.Collector.GetSnapshot()).Message;
        Assert.Contains(PaymentId.ToString(), line, StringComparison.Ordinal);
        Assert.Contains("422", line, StringComparison.Ordinal);
        Assert.DoesNotContain(Phone, line, StringComparison.Ordinal);
        Assert.DoesNotContain(PublicKey, line, StringComparison.Ordinal);
        Assert.DoesNotContain("errors", line, StringComparison.Ordinal);
    }

    // --- Redemander l'état ---

    [Fact]
    public async Task R8_the_state_is_asked_by_the_provider_reference_escaped_in_the_address()
    {
        _server.Answer(HttpStatusCode.OK, Transaction("processing"));

        await Provider().GetOutcome(PaymentId, "trx.a/../b?c", TestContext.Current.CancellationToken);

        var call = Assert.Single(_server.Calls);
        Assert.Equal(("GET", "https://api.notchpay.co/payments/trx.a%2F..%2Fb%3Fc", PublicKey), (call.Method, call.Url, call.Authorization));
    }

    [Theory]
    [InlineData("1000", 1_000)]
    [InlineData("250", 250)]
    public async Task R9_a_complete_payment_is_confirmed_with_the_amount_the_provider_says(string amount, long expected)
    {
        _server.Answer(HttpStatusCode.OK, Transaction("complete", amount));

        Assert.Equal(PaymentOutcome.Confirmed(expected, "XAF"), await Outcome());
    }

    [Theory]
    [InlineData("canceled")]
    [InlineData("failed")]
    [InlineData("rejected")]
    [InlineData("abandoned")]
    public async Task R13_a_final_state_without_payment_refuses_it(string status)
    {
        _server.Answer(HttpStatusCode.OK, Transaction(status));

        Assert.Equal(PaymentOutcome.Refused, await Outcome());
    }

    [Theory]
    [InlineData("pending")]
    [InlineData("processing")]
    [InlineData("incomplete")]
    [InlineData("something-new")]
    [InlineData("expired")]
    [InlineData("refunded")]
    [InlineData("partialy-refunded")]
    public async Task R11_any_other_state_concludes_nothing(string status)
    {
        _server.Answer(HttpStatusCode.OK, Transaction(status));

        Assert.Null(await Outcome());
    }

    [Theory]
    [InlineData("complete", "1000", "0193d5a0-0000-7000-8000-0000000000ff")]
    [InlineData("failed", "1000", "0193d5a0-0000-7000-8000-0000000000ff")]
    [InlineData("complete", "1000.5", null)]
    public async Task R9_another_payment_or_an_amount_with_decimals_concludes_nothing(string status, string amount, string? merchant)
    {
        _server.Answer(HttpStatusCode.OK, Transaction(status, amount, merchant: merchant));

        Assert.Null(await Outcome());
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task R11_an_error_while_asking_the_state_is_raised_for_the_next_round(HttpStatusCode status)
    {
        _server.Answer(status, Transaction("complete"));

        await Assert.ThrowsAsync<HttpRequestException>(Outcome);
    }

    // --- Webhook ---

    [Theory]
    [InlineData("missing")]
    [InlineData("other-secret")]
    [InlineData("not-hex")]
    [InlineData("other-body")]
    public async Task R8_a_badly_signed_webhook_is_refused_without_asking_anything(string fault)
    {
        var body = """{"type":"payment.complete","data":{"reference":"trx.test_AbC123"}}""";
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (fault != "missing")
        {
            headers["x-notch-signature"] = fault switch
            {
                "other-secret" => Sign(body, "hsk_test.autre"),
                "not-hex" => "zz",
                _ => Sign(body + " ", WebhookSecret),
            };
        }

        await Assert.ThrowsAsync<PaymentWebhookInvalid>(
            () => Provider().ReadNotification(headers, Encoding.UTF8.GetBytes(body), TestContext.Current.CancellationToken));

        Assert.Empty(_server.Calls);
    }

    /// <summary>Vu le 2026-12-27, absent de leur documentation : ce message arrive sans signature quand on déclare le webhook chez eux.</summary>
    [Fact]
    public async Task R8_the_unsigned_check_of_a_new_endpoint_is_accepted_and_does_nothing()
    {
        Assert.Null(await ReadUnsigned(EndpointCheck));

        Assert.Empty(_server.Calls);
    }

    [Theory]
    [InlineData("""{"type":"payment.complete","data":{"reference":"trx.test_AbC123","type":"verification.test"}}""")]
    [InlineData("""{"type":"verification.test","data":{"reference":"trx.test_AbC123"}} suite""")]
    [InlineData("""["verification.test"]""")]
    [InlineData("""{"type":["verification.test"]}""")]
    [InlineData("""{"\uD800":1}""")]
    [InlineData("")]
    public async Task R8_any_other_unsigned_message_stays_refused(string body)
    {
        await Assert.ThrowsAsync<PaymentWebhookInvalid>(() => ReadUnsigned(body));

        Assert.Empty(_server.Calls);
    }

    /// <summary>Une clé de hachage fausse ferait refuser tous les vrais messages sans que rien ne le dise : la relance confirme à leur place.</summary>
    [Fact]
    public async Task R8_a_refused_signature_is_noted_without_the_body()
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["x-notch-signature"] = "00" };

        await Assert.ThrowsAsync<PaymentWebhookInvalid>(
            () => Provider().ReadNotification(headers, Encoding.UTF8.GetBytes(Phone), TestContext.Current.CancellationToken));

        var line = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Warning, line.Level);
        Assert.DoesNotContain(Phone, line.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task R11_a_refund_made_at_the_provider_is_reported_and_concludes_nothing()
    {
        _server.Answer(HttpStatusCode.OK, Transaction("refunded"));

        Assert.Null(await Outcome());

        Assert.Equal([PaymentId], _alerts.RefundedFor);
    }

    [Fact]
    public async Task R8_a_badly_signed_check_is_refused()
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["x-notch-signature"] = Sign(EndpointCheck, "hsk_test.autre") };

        await Assert.ThrowsAsync<PaymentWebhookInvalid>(
            () => Provider().ReadNotification(headers, Encoding.UTF8.GetBytes(EndpointCheck), TestContext.Current.CancellationToken));
    }

    [Theory]
    // La forme reçue du bac à sable le 2026-12-27, avec des identifiants factices.
    [InlineData("""{"id":"whc_test.AbC123","event":"payment.complete","data":{"amount":1000,"sandbox":1,"reference":"trx.test_AbC123","merchant_reference":"0193d5a0-0000-7000-8000-0000000000b1","status":"complete","currency":"XAF"}}""")]
    [InlineData("""{"data":{"reference":"trx.test_AbC123"}}""")]
    [InlineData("""{"data":{"id":"trx.test_AbC123"}}""")]
    [InlineData("""{"data":{"transaction":{"reference":"trx.test_AbC123"}}}""")]
    [InlineData("""{"transaction":{"reference":"trx.test_AbC123"}}""")]
    [InlineData("""{"data":{"reference":"0193d5a0-0000-7000-8000-0000000000b1","id":"trx.test_AbC123"}}""")]
    public async Task R8_a_signed_webhook_is_settled_by_the_state_asked_to_the_provider_not_by_its_body(string body)
    {
        _server.Answer(HttpStatusCode.OK, Transaction("complete"));

        var notification = await Notify(body);

        Assert.Equal(new PaymentNotification(PaymentId, Trx, PaymentOutcome.Confirmed(1_000, "XAF")), notification);
        Assert.Equal("https://api.notchpay.co/payments/trx.test_AbC123", Assert.Single(_server.Calls).Url);
    }

    [Fact]
    public async Task R13_a_webhook_of_a_failed_payment_refuses_it_whatever_its_body_claims()
    {
        _server.Answer(HttpStatusCode.OK, Transaction("failed"));

        var notification = await Notify("""{"type":"payment.complete","data":{"reference":"trx.test_AbC123","status":"complete"}}""");

        Assert.Equal(new PaymentNotification(PaymentId, Trx, PaymentOutcome.Refused), notification);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("not json")]
    [InlineData("""{"data":"trx.test_AbC123"}""")]
    [InlineData("""{"data":{"reference":12}}""")]
    [InlineData("""{"data":{"reference":"trx.a/../b"}}""")]
    [InlineData("""{"data":{"reference":"trx."}}""")]
    [InlineData("""{"data":{"reference":"trx.abc\n"}}""")]
    public async Task R8_a_signed_webhook_without_a_provider_reference_ends_nothing(string body)
    {
        Assert.Null(await Notify(body));

        Assert.Empty(_server.Calls);
    }

    [Fact]
    public async Task I5_a_complete_amount_with_decimals_is_reported()
    {
        _server.Answer(HttpStatusCode.OK, Transaction("complete", "1000.5"));

        Assert.Null(await Outcome());
        Assert.Equal([PaymentId], _alerts.PaidWithoutCreditFor);
    }

    [Theory]
    [InlineData("true", "Production", false)]
    [InlineData("1", "Production", false)]
    [InlineData("false", "Production", true)]
    [InlineData("0", "Production", true)]
    [InlineData("true", "Staging", true)]
    public async Task A_sandbox_transaction_concludes_nothing_in_production(string sandbox, string environment, bool concluded)
    {
        _environment = environment;
        _server.Answer(HttpStatusCode.OK, Transaction("complete").Replace("\"sandbox\":1", $"\"sandbox\":{sandbox}", StringComparison.Ordinal));

        Assert.Equal(concluded, await Outcome() is not null);
        Assert.Equal(concluded ? 0 : 1, _logger.Collector.GetSnapshot().Count(r => r.Level == LogLevel.Warning));
    }

    [Fact]
    public async Task R8_a_signed_webhook_without_reference_is_noted_without_its_body()
    {
        Assert.Null(await Notify($$$"""{"data":{"phone":"{{{Phone}}}"}}"""));

        var line = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Warning, line.Level);
        Assert.DoesNotContain(Phone, line.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "processing", null)]
    [InlineData(HttpStatusCode.OK, "complete", "commande-d-un-autre")]
    [InlineData(HttpStatusCode.NotFound, "complete", null)]
    public async Task R11_a_signed_webhook_waits_when_the_state_says_nothing_yet(HttpStatusCode status, string state, string? merchant)
    {
        _server.Answer(status, Transaction(state, merchant: merchant));

        Assert.Null(await Notify("""{"data":{"reference":"trx.test_AbC123"}}"""));
    }

    [Fact]
    public async Task N5_a_signed_webhook_about_a_transaction_notch_pay_does_not_know_is_noted()
    {
        _server.Answer(HttpStatusCode.NotFound, Transaction("complete"));

        await Notify("""{"data":{"reference":"trx.test_AbC123"}}""");

        var line = Assert.Single(_logger.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Warning, line.Level);
        Assert.DoesNotContain("trx.", line.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("network")]
    [InlineData("timeout")]
    [InlineData("html")]
    [InlineData("empty-object")]
    [InlineData("too-large")]
    public async Task R11_a_signed_webhook_whose_state_cannot_be_read_asks_to_be_sent_again(string failure)
    {
        Fail(failure);

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Notify("""{"data":{"reference":"trx.test_AbC123"}}"""));
    }

    [Theory]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.Unauthorized)]
    public async Task R11_a_signed_webhook_answered_by_an_error_asks_to_be_sent_again(HttpStatusCode status)
    {
        _server.Answer(status, Transaction("complete"));

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Notify("""{"data":{"reference":"trx.test_AbC123"}}"""));
    }

    [Theory]
    [InlineData("CI", PaymentMethod.Wave, "ci.wave")]
    [InlineData("CI", PaymentMethod.MoovMoney, "ci.moov")]
    [InlineData("SN", PaymentMethod.OrangeMoney, "sn.orange")]
    [InlineData("SN", PaymentMethod.FreeMoney, "sn.free")]
    [InlineData("BJ", PaymentMethod.MtnMomo, "bj.mtn")]
    [InlineData("BF", PaymentMethod.OrangeMoney, "bf.orange")]
    public async Task UC115_the_operator_is_the_one_of_the_country(string country, PaymentMethod method, string channel)
    {
        _server.Answer(HttpStatusCode.Created, Transaction("pending", currency: "XOF"));
        _server.Answer(HttpStatusCode.Accepted, "{}");

        await Collect(method, "XOF", country);

        Assert.Contains($"\"channel\":\"{channel}\"", _server.Calls[1].Body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("SN", PaymentMethod.Wave)]
    [InlineData("CM", PaymentMethod.MoovMoney)]
    [InlineData("GH", PaymentMethod.MtnMomo)]
    public async Task UC115_an_operator_unknown_in_the_country_never_leaves(string country, PaymentMethod method)
    {
        await Assert.ThrowsAsync<PaymentUnavailable>(() => Collect(method, "XOF", country));

        Assert.False(await Provider().IsActivated(country, method, TestContext.Current.CancellationToken));
        Assert.Empty(_server.Calls);
    }

    [Theory]
    [InlineData("CM", PaymentMethod.MtnMomo, true)]
    [InlineData("CI", PaymentMethod.Wave, false)]
    [InlineData("CI", PaymentMethod.OrangeMoney, false)]
    public async Task UC115_R1_only_an_operator_activated_on_our_account_is(string country, PaymentMethod method, bool activated)
    {
        _server.Answer(HttpStatusCode.OK, """
            {"code":200,"items":[{"id":"cm.mtn","countries":["CM"],"active":true,"live":true},{"id":"ci.wave","countries":["CI"],"active":false,"live":true},null]}
            """);

        Assert.Equal(activated, await Provider().IsActivated(country, method, TestContext.Current.CancellationToken));
        Assert.EndsWith("/channels", _server.Calls[0].Url, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("network")]
    [InlineData("timeout")]
    [InlineData("html")]
    [InlineData("empty-object")]
    public async Task UC115_R1_a_list_that_cannot_be_read_says_try_again(string failure)
    {
        Fail(failure);

        await Assert.ThrowsAsync<PaymentUnavailable>(
            () => Provider().IsActivated("CM", PaymentMethod.MtnMomo, TestContext.Current.CancellationToken));
    }

    // --- Mise en place ---

    private NotchPayPaymentProvider Provider() => new(
        _server,
        Options.Create(new PaymentOptions { NotchPay = new NotchPayOptions { PublicKey = PublicKey, WebhookSecret = WebhookSecret } }),
        new HostingEnvironment { EnvironmentName = _environment },
        _alerts,
        _logger);

    private static PaymentCollectionRequest Request(PaymentMethod method = PaymentMethod.MtnMomo, string currency = "XAF", string country = "CM") =>
        new(PaymentId, 1_000, currency, country, method, Phone);

    /// <summary>Les deux étapes, comme le handler les enchaîne.</summary>
    private async Task<string> Collect(PaymentMethod method = PaymentMethod.MtnMomo, string currency = "XAF", string country = "CM")
    {
        var provider = Provider();
        var request = Request(method, currency, country);
        var reference = await provider.Prepare(request, TestContext.Current.CancellationToken);
        await provider.Charge(request, reference, TestContext.Current.CancellationToken);
        return reference;
    }

    private Task<PaymentOutcome?> Outcome() => Provider().GetOutcome(PaymentId, Trx, TestContext.Current.CancellationToken);

    private Task<PaymentNotification?> ReadUnsigned(string body) => Provider().ReadNotification(
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), Encoding.UTF8.GetBytes(body), TestContext.Current.CancellationToken);

    private Task<PaymentNotification?> Notify(string body) => Provider().ReadNotification(
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["X-Notch-Signature"] = Sign(body, WebhookSecret) },
        Encoding.UTF8.GetBytes(body),
        TestContext.Current.CancellationToken);

    private static string Sign(string body, string secret) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body)));

    private static string Transaction(string status, string amount = "1000", string currency = "XAF", string? merchant = null, string reference = Trx) =>
        $$"""
        {"status":"Accepted","code":201,"transaction":{"amount":{{amount}},"reference":{{JsonSerializer.Serialize(reference)}},
        "merchant_reference":"{{merchant ?? PaymentId.ToString()}}","status":"{{status}}","currency":"{{currency}}","sandbox":1 } }
        """;

    private void Fail(string failure) => _ = failure switch
    {
        "network" => _server.Then(_ => throw new HttpRequestException("coupure")),
        "timeout" => _server.Then(_ => throw new TaskCanceledException("délai")),
        "html" => _server.Answer(HttpStatusCode.OK, "<html>"),
        "empty-object" => _server.Answer(HttpStatusCode.OK, "{}"),
        _ => _server.Answer(HttpStatusCode.OK, new string(' ', 70 * 1024) + Transaction("pending")),
    };

    private static HttpResponseMessage Reply(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class RecordedAlerts : IPaymentAlerts
    {
        public List<Guid> PaidWithoutCreditFor { get; } = [];

        public List<Guid> RefundedFor { get; } = [];

        public void PaidWithoutCredit(Guid paymentId) => PaidWithoutCreditFor.Add(paymentId);

        public void Refunded(Guid paymentId) => RefundedFor.Add(paymentId);

        public void CreditedLate(Guid paymentId) => Assert.Fail("Alerte inattendue.");

        public void AnswerForAnotherReference(Guid paymentId) => Assert.Fail("Alerte inattendue.");

        public void AnswerForUnknownPayment(Guid paymentId) => Assert.Fail("Alerte inattendue.");
    }

    private sealed record Call(string Method, string Url, string Authorization, string Body);

    private sealed class FakeNotchPay : HttpMessageHandler, IHttpClientFactory
    {
        private readonly Queue<Func<CancellationToken, HttpResponseMessage>> _answers = new();

        public List<Call> Calls { get; } = [];

        public FakeNotchPay Then(Func<CancellationToken, HttpResponseMessage> answer)
        {
            _answers.Enqueue(answer);
            return this;
        }

        public FakeNotchPay Answer(HttpStatusCode status, string body) => Then(_ => Reply(status, body));

        public HttpClient CreateClient(string name)
        {
            var client = new HttpClient(this, disposeHandler: false);
            NotchPayPaymentProvider.Configure(client, new NotchPayOptions());
            return client;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Calls.Add(new Call(
                request.Method.Method,
                request.RequestUri!.AbsoluteUri,
                request.Headers.TryGetValues("Authorization", out var values) ? string.Join(",", values) : "",
                request.Content is null ? "" : await request.Content.ReadAsStringAsync(CancellationToken.None)));
            return _answers.Dequeue()(cancellationToken);
        }
    }
}