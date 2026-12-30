using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using CvIa.Application.Billing.Ports;
using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Billing.Payments;
using CvIa.Infrastructure.Billing.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-023 en E2E avec Notch Pay, sur la base telle que les migrations la posent ; seul son serveur est remplacé.</summary>
public sealed class RechargeByNotchPayTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string WebhookSecret = "hsk_test.secret-factice";
    private const string Trx = "trx.test_e2e";
    private const string StandardPackId = "0193f2c0-0000-7000-8000-000000000002";

    private readonly FakeNotchPayServer _notchPay = new();
    private readonly RecordedPaymentAlerts _alerts = new();
    private readonly Meeting _meeting = new();
    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync() => _api = await CandidateApi.Start(
        postgres,
        new DateTimeOffset(2026, 12, 26, 9, 0, 0, TimeSpan.Zero),
        services =>
        {
            services.AddHttpClient(NotchPayPaymentProvider.ClientName).ConfigurePrimaryHttpMessageHandler(() => _notchPay);
            services.AddSingleton<IPaymentAlerts>(_alerts);
            services.AddScoped<IPaymentRepository>(
                scope => new MeetingPayments(ActivatorUtilities.CreateInstance<EfPaymentRepository>(scope), _meeting));
        },
        new Dictionary<string, string>
        {
            ["Billing:Payments:NotchPay:PublicKey"] = "pk_test.cle-factice",
            ["Billing:Payments:NotchPay:WebhookSecret"] = WebhookSecret,
        },
        simulatedPayments: false);

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task S1_R8_a_signed_webhook_credits_what_notch_pay_answers_when_asked()
    {
        var access = await _api.SignUp();
        var paymentId = await Pay(access);

        _notchPay.State = "complete";
        Assert.Equal(HttpStatusCode.OK, await Webhook(WebhookSecret));
        await _api.Relay();

        Assert.Equal("confirmed", await Status(access, paymentId));
        Assert.Equal(35, await _api.Balance(access));
    }

    [Fact]
    public async Task R8_a_signed_webhook_of_a_payment_still_running_is_accepted_and_changes_nothing()
    {
        var access = await _api.SignUp();
        var paymentId = await Pay(access);

        Assert.Equal(HttpStatusCode.OK, await Webhook(WebhookSecret));

        Assert.Equal("pending", await Status(access, paymentId));
    }

    [Fact]
    public async Task S12_R8_a_badly_signed_webhook_is_refused()
    {
        var access = await _api.SignUp();
        var paymentId = await Pay(access);

        _notchPay.State = "complete";
        Assert.Equal(HttpStatusCode.Unauthorized, await Webhook("hsk_test.autre"));

        Assert.Equal("pending", await Status(access, paymentId));
    }

    [Fact]
    public async Task S9_R10_the_same_webhook_received_eight_times_at_once_credits_once()
    {
        var access = await _api.SignUp();
        await Pay(access);
        _notchPay.State = "complete";

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Webhook(WebhookSecret)));
        await _api.Relay();
        await _api.Relay();

        Assert.All(answers, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal(35, await _api.Balance(access));
    }

    [Fact]
    public async Task R7_the_same_request_twice_at_once_charges_once_and_names_one_payment()
    {
        var access = await _api.SignUp();
        _meeting.Expected = 2;

        var answers = await Task.WhenAll(TryPay(access, "key-1"), TryPay(access, "key-1"));

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.Created, answer.Status));
        Assert.Single(answers.Select(answer => answer.PaymentId).Distinct());
        Assert.Equal(1, _notchPay.Charges);
    }

    [Fact]
    public async Task R6_two_different_requests_at_once_charge_the_phone_once()
    {
        var access = await _api.SignUp();
        _meeting.Expected = 2;

        var answers = await Task.WhenAll(TryPay(access, "key-1"), TryPay(access, "key-2"));

        Assert.Equal(1, _notchPay.Charges);
        Assert.Single(answers, answer => answer.Status == HttpStatusCode.Created);
        Assert.Single(answers, answer => answer.Code == "PAYMENT_ALREADY_PENDING");
    }

    [Fact]
    public async Task R15_a_number_asked_five_times_in_an_hour_by_several_accounts_is_left_alone()
    {
        for (var i = 1; i <= 5; i++)
        {
            Assert.Equal(HttpStatusCode.Created, (await TryPay(await _api.SignUp($"61234560{i}"), "key-1")).Status);
        }

        var sixth = await _api.SignUp("612345606");
        var refused = await TryPay(sixth, "key-1");
        var otherNumber = await TryPay(sixth, "key-1", payer: "690000000");

        Assert.Equal((HttpStatusCode.TooManyRequests, "PAYER_NUMBER_LIMIT_REACHED"), (refused.Status, refused.Code));
        Assert.Equal(HttpStatusCode.Created, otherNumber.Status);
        Assert.Equal(6, _notchPay.Charges);
    }

    [Fact]
    public async Task R15_two_accounts_at_once_do_not_pass_the_limit_together()
    {
        for (var i = 1; i <= 4; i++)
        {
            await TryPay(await _api.SignUp($"61234560{i}"), "key-1");
        }

        var (fifth, sixth) = (await _api.SignUp("612345605"), await _api.SignUp("612345606"));
        _meeting.Expected = 2;

        var answers = await Task.WhenAll(TryPay(fifth, "key-1"), TryPay(sixth, "key-1"));

        Assert.Single(answers, answer => answer.Status == HttpStatusCode.Created);
        Assert.Single(answers, answer => answer.Code == "PAYER_NUMBER_LIMIT_REACHED");
        Assert.Equal(5, _notchPay.Charges);
    }

    [Fact]
    public async Task R15_a_request_that_never_reached_the_phone_does_not_count()
    {
        var access = await _api.SignUp();
        _notchPay.ChargeStatus = HttpStatusCode.PaymentRequired;
        for (var i = 1; i <= 5; i++)
        {
            Assert.Equal(HttpStatusCode.ServiceUnavailable, (await TryPay(access, $"key-{i}")).Status);
        }

        _notchPay.ChargeStatus = HttpStatusCode.Accepted;

        Assert.Equal(HttpStatusCode.Created, (await TryPay(access, "key-6")).Status);
    }

    [Fact]
    public async Task R8_the_unsigned_check_of_a_new_endpoint_gets_200()
    {
        using var client = _api.Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var check = new StringContent("""{"type":"verification.test","data":{"message":"check"}}""", Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(new Uri("/api/v1/webhooks/payments/notchpay", UriKind.Relative), check, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task R8_a_signed_webhook_of_a_payment_unknown_to_us_is_accepted_and_ignored()
    {
        _notchPay.State = "failed";
        _notchPay.MerchantReference = Guid.CreateVersion7().ToString();

        Assert.Equal(HttpStatusCode.OK, await Webhook(WebhookSecret));

        Assert.Empty(_alerts.PaidWithoutCreditFor);
    }

    [Fact]
    public async Task N4_money_taken_for_a_payment_unknown_to_us_is_reported_as_money_without_credit()
    {
        var unknown = Guid.CreateVersion7();
        _notchPay.State = "complete";
        _notchPay.MerchantReference = unknown.ToString();

        Assert.Equal(HttpStatusCode.OK, await Webhook(WebhookSecret));

        Assert.Equal([unknown], _alerts.PaidWithoutCreditFor);
    }

    [Fact]
    public async Task I3_the_provider_reference_is_recorded_when_the_phone_is_asked()
    {
        var access = await _api.SignUp();
        List<string> recorded = [];
        _notchPay.OnCharge = async () => recorded = await _api.Db(db =>
            db.Database.SqlQuery<string>($"SELECT provider_ref AS \"Value\" FROM payment_launches").ToListAsync());

        await Pay(access);

        Assert.Equal([Trx], recorded);
    }

    [Fact]
    public async Task R11_a_webhook_whose_state_cannot_be_read_is_refused_then_credits_when_sent_again()
    {
        var access = await _api.SignUp();
        var paymentId = await Pay(access);
        _notchPay.State = "complete";
        _notchPay.IsDown = true;

        Assert.Equal(HttpStatusCode.ServiceUnavailable, await Webhook(WebhookSecret));
        Assert.Equal("pending", await Status(access, paymentId));

        _notchPay.IsDown = false;
        Assert.Equal(HttpStatusCode.OK, await Webhook(WebhookSecret));
        await _api.Relay();
        Assert.Equal(35, await _api.Balance(access));
    }

    [Fact]
    public async Task R8_a_webhook_naming_another_reference_changes_nothing()
    {
        var access = await _api.SignUp();
        var paymentId = await Pay(access);
        _notchPay.State = "complete";

        Assert.Equal(HttpStatusCode.OK, await Webhook(WebhookSecret, "trx.test_other"));

        Assert.Equal("pending", await Status(access, paymentId));
    }

    private async Task<Guid> Pay(string access)
    {
        var started = await _api.Expect(
            HttpStatusCode.Created,
            access,
            HttpMethod.Post,
            "/api/v1/me/payments",
            new { packId = StandardPackId, credits = 30, priceMinor = 2_500, method = "mtn_momo", payerNationalNumber = "670000000" },
            "key-1");
        return started.GetProperty("paymentId").GetGuid();
    }

    private async Task<(HttpStatusCode Status, Guid? PaymentId, string? Code)> TryPay(string access, string key, string payer = "670000000")
    {
        using var response = await _api.Send(
            access,
            HttpMethod.Post,
            "/api/v1/me/payments",
            new { packId = StandardPackId, credits = 30, priceMinor = 2_500, method = "mtn_momo", payerNationalNumber = payer },
            key);
        var body = await CandidateApi.Body(response);
        return (
            response.StatusCode,
            body.TryGetProperty("paymentId", out var id) ? id.GetGuid() : null,
            body.TryGetProperty("code", out var code) ? code.GetString() : null);
    }

    private async Task<string?> Status(string access, Guid paymentId) =>
        (await _api.Read(access, $"/api/v1/me/payments/{paymentId}")).GetProperty("status").GetString();

    private async Task<HttpStatusCode> Webhook(string secret, string reference = Trx)
    {
        var json = $$$"""{"type":"payment.complete","data":{"reference":"{{{reference}}}"}}""";
        using var client = _api.Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/payments/notchpay")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        request.Headers.Add(
            "x-notch-signature",
            Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(json))));
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    /// <summary>Initialise, accepte le débit, puis répond à la lecture avec <see cref="State"/>.</summary>
    private sealed class FakeNotchPayServer : HttpMessageHandler
    {
        private int _charges;
        private int _initialisations;

        public string State { get; set; } = "processing";

        public string MerchantReference { get; set; } = "";

        public bool IsDown { get; set; }

        public HttpStatusCode ChargeStatus { get; set; } = HttpStatusCode.Accepted;

        /// <summary>Combien de fois le téléphone du payeur a été sollicité.</summary>
        public int Charges => _charges;

        public Func<Task> OnCharge { get; set; } = () => Task.CompletedTask;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var (reference, merchantReference) = (Trx, MerchantReference);
            var initialisation = request.Method == HttpMethod.Post && request.RequestUri!.AbsolutePath == "/payments";
            if (initialisation)
            {
                using var sent = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
                MerchantReference = sent.RootElement.GetProperty("reference").GetString()!;
                merchantReference = MerchantReference;
                reference = Interlocked.Increment(ref _initialisations) is var rank && rank == 1 ? Trx : $"{Trx}_{rank}";
            }

            else if (request.Method == HttpMethod.Post)
            {
                Interlocked.Increment(ref _charges);
                await OnCharge();
                if (ChargeStatus != HttpStatusCode.Accepted)
                {
                    return new HttpResponseMessage(ChargeStatus);
                }
            }
            else if (IsDown)
            {
                return new HttpResponseMessage(HttpStatusCode.BadGateway);
            }

            var body = JsonSerializer.Serialize(new
            {
                transaction = new { amount = 2_500, currency = "XAF", reference, merchant_reference = merchantReference, status = State },
            });
            return new HttpResponseMessage(initialisation ? HttpStatusCode.Created : HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
        }
    }
}