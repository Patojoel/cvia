using CvIa.Application.Billing.Ports;
using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Billing.Payments;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CvIa.IntegrationTests.Evaluation;

/// <summary>
/// L'adaptateur contre le vrai bac à sable de Notch Pay, avec ses numéros d'essai. Sauté sauf avec <c>NOTCHPAY_SANDBOX=1</c> :
/// <c>NOTCHPAY_SANDBOX=1 dotnet test --project tests/CvIa.IntegrationTests --filter-class "*NotchPaySandbox"</c>.
/// Les clés viennent des user-secrets et ne sont jamais affichées ; une clé réelle est refusée.
/// </summary>
public sealed class NotchPaySandbox
{
    [Theory]
    [InlineData("+237670000000", PaymentMethod.MtnMomo, true)]
    [InlineData("+237670000001", PaymentMethod.MtnMomo, false)]
    [InlineData("+237690000000", PaymentMethod.OrangeMoney, true)]
    public async Task A_sandbox_number_ends_as_documented(string phone, PaymentMethod method, bool paid)
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("NOTCHPAY_SANDBOX") == "1", "NOTCHPAY_SANDBOX=1 non posé.");
        var settings = new ConfigurationBuilder().AddUserSecrets(typeof(Program).Assembly).Build()
            .GetSection("Billing:Payments:NotchPay").Get<NotchPayOptions>();
        Assert.SkipUnless(settings?.PublicKey?.StartsWith("pk_test.", StringComparison.Ordinal) == true, "Aucune clé publique de test Notch Pay.");

        await using var services = new ServiceCollection()
            .AddHttpClient(NotchPayPaymentProvider.ClientName, client => NotchPayPaymentProvider.Configure(client, settings))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false })
            .Services.BuildServiceProvider();
        var provider = new NotchPayPaymentProvider(
            services.GetRequiredService<IHttpClientFactory>(), Options.Create(new PaymentOptions { NotchPay = settings }),
            new HostingEnvironment { EnvironmentName = "Development" }, new LogPaymentAlerts(NullLogger<LogPaymentAlerts>.Instance),
            NullLogger<NotchPayPaymentProvider>.Instance);
        var paymentId = Guid.CreateVersion7();
        var ct = TestContext.Current.CancellationToken;

        var request = new PaymentCollectionRequest(paymentId, 1_000, "XAF", "CM", method, phone);
        var reference = await provider.Prepare(request, ct);
        await provider.Charge(request, reference, ct);

        PaymentOutcome? outcome = null;
        for (var attempt = 0; outcome is null && attempt < 30; attempt++)
        {
            await Task.Delay(TimeSpan.FromSeconds(3), ct);
            outcome = await provider.GetOutcome(paymentId, reference, ct);
        }

        Assert.Equal(paid ? PaymentOutcome.Confirmed(1_000, "XAF") : PaymentOutcome.Refused, outcome);
    }
}