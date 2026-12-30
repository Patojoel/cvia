using CvIa.Application.Billing.Ports;
using CvIa.Infrastructure.Billing;
using CvIa.Infrastructure.Billing.Payments;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace CvIa.IntegrationTests.Providers;

/// <summary>UC-023 : quelles clés Notch Pay sont acceptées selon l'environnement, et quand le fournisseur est branché.</summary>
public sealed class NotchPaySettingsTests
{
    private const string TestPublic = "pk_test.publique-factice";
    private const string TestSecret = "hsk_test.secret-factice";
    private const string LivePublic = "pk.publique-factice-reelle";
    private const string LiveSecret = "hsk.secret-factice-reel";

    [Theory]
    [InlineData("Development", null, null, true)]
    [InlineData("Production", null, null, true)]
    [InlineData("Development", TestPublic, TestSecret, true)]
    [InlineData("Test", TestPublic, TestSecret, true)]
    [InlineData("Development", LivePublic, TestSecret, false)]
    [InlineData("Test", TestPublic, LiveSecret, false)]
    [InlineData("Staging", TestPublic, TestSecret, true)]
    [InlineData("Staging", LivePublic, LiveSecret, true)]
    [InlineData("Production", LivePublic, LiveSecret, true)]
    [InlineData("Production", TestPublic, LiveSecret, false)]
    [InlineData("Production", LivePublic, TestSecret, false)]
    [InlineData("Development", TestPublic, null, false)]
    [InlineData("Production", null, LiveSecret, false)]
    public void The_keys_must_be_both_set_and_match_the_environment(string environment, string? publicKey, string? secret, bool accepted)
    {
        var result = Validate(environment, new NotchPayOptions { PublicKey = publicKey, WebhookSecret = secret });

        Assert.Equal(accepted, result.Succeeded);
        var message = result.FailureMessage ?? "";
        Assert.DoesNotContain("factice", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("http://api.notchpay.co")]
    [InlineData("api.notchpay.co")]
    [InlineData("")]
    public void The_address_must_be_https(string address) =>
        Assert.False(Validate("Development", new NotchPayOptions { PublicKey = TestPublic, WebhookSecret = TestSecret, BaseUrl = address }).Succeeded);

    [Theory]
    [InlineData("Development", " pk_test.x", "hsk_test.y")]
    [InlineData("Test", "pk_test.x", "hsk_test.y ")]
    [InlineData("Staging", "pk_test.x y", "hsk_test.y")]
    [InlineData("Production", "pk.x\n", "hsk.y")]
    public void A_key_with_a_space_is_refused(string environment, string publicKey, string secret) =>
        Assert.False(Validate(environment, new NotchPayOptions { PublicKey = publicKey, WebhookSecret = secret }).Succeeded);

    [Theory]
    [InlineData("pk.x", "hsk.y", true)]
    [InlineData("pk_live.x", "hsk_live.y", true)]
    [InlineData("sk.x", "hsk.y", false)]
    [InlineData("pk.x", "secret", false)]
    [InlineData("pk_sandbox.x", "hsk.y", false)]
    public void Production_takes_only_keys_that_look_live(string publicKey, string secret, bool accepted) =>
        Assert.Equal(accepted, Validate("Production", new NotchPayOptions { PublicKey = publicKey, WebhookSecret = secret }).Succeeded);

    [Theory]
    [InlineData("Production", "https://api.notchpay.co/", true)]
    [InlineData("Production", "https://autre.test", false)]
    [InlineData("Production", "https://api.notchpay.co.autre.test", false)]
    [InlineData("Production", "https://api.notchpay.co@autre.test", false)]
    [InlineData("Development", "https://autre.test", true)]
    public void Production_talks_only_to_notch_pay(string environment, string address, bool accepted)
    {
        var keys = environment == "Production" ? (LivePublic, LiveSecret) : (TestPublic, TestSecret);

        Assert.Equal(accepted, Validate(environment, new NotchPayOptions { PublicKey = keys.Item1, WebhookSecret = keys.Item2, BaseUrl = address }).Succeeded);
    }

    [Fact]
    public void Money_taken_without_credit_is_an_error_that_names_the_payment_only()
    {
        var logger = new FakeLogger<LogPaymentAlerts>();
        var paymentId = Guid.CreateVersion7();

        new LogPaymentAlerts(logger).PaidWithoutCredit(paymentId);

        var line = Assert.Single(logger.Collector.GetSnapshot());
        Assert.Equal(LogLevel.Error, line.Level);
        Assert.Contains("encaissé sans crédit", line.Message, StringComparison.Ordinal);
        Assert.Contains(paymentId.ToString(), line.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void N6_the_same_alert_on_the_same_payment_is_written_once()
    {
        var logger = new FakeLogger<LogPaymentAlerts>();
        var alerts = new LogPaymentAlerts(logger);
        var (first, second) = (Guid.CreateVersion7(), Guid.CreateVersion7());

        alerts.PaidWithoutCredit(first);
        alerts.PaidWithoutCredit(first);
        alerts.AnswerForAnotherReference(first);
        alerts.PaidWithoutCredit(second);

        Assert.Equal([LogLevel.Error, LogLevel.Warning, LogLevel.Error], logger.Collector.GetSnapshot().Select(line => line.Level));
    }

    [Fact]
    public void The_client_is_bounded_in_time_and_size()
    {
        using var client = new HttpClient();

        NotchPayPaymentProvider.Configure(client, new NotchPayOptions());

        Assert.Equal(new Uri("https://api.notchpay.co/"), client.BaseAddress);
        Assert.Equal(TimeSpan.FromSeconds(20), client.Timeout);
        Assert.Equal(64 * 1024, client.MaxResponseContentBufferSize);
    }

    [Theory]
    [InlineData(TestPublic, TestSecret, true)]
    [InlineData(null, null, false)]
    public void The_provider_is_plugged_only_when_its_keys_are_set(string? publicKey, string? secret, bool plugged)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Billing:Payments:NotchPay:PublicKey"] = publicKey,
                ["Billing:Payments:NotchPay:WebhookSecret"] = secret,
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = "Test" });
        services.AddLogging();
        services.AddBillingInfrastructure();
        using var provider = services.BuildServiceProvider();

        Assert.Equal(plugged, provider.GetRequiredService<IPaymentProviders>().Find("notchpay") is not null);
    }

    private static Microsoft.Extensions.Options.ValidateOptionsResult Validate(string environment, NotchPayOptions notchPay) =>
        new PaymentOptionsValidator(new HostingEnvironment { EnvironmentName = environment })
            .Validate(null, new PaymentOptions { NotchPay = notchPay });
}