using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>
/// Le simulateur confirme n'importe quel paiement : il n'existe qu'en Development et Test, et son secret doit être long. Les clés Notch Pay
/// vont par deux et suivent l'environnement : de test hors Production, d'apparence réelle en Production (préfixes à vérifier avec la vraie
/// clé), les deux en Staging. Aucun message ne cite une clé.
/// </summary>
internal sealed class PaymentOptionsValidator(IHostEnvironment environment) : IValidateOptions<PaymentOptions>
{
    public const int MinSecretLength = 32;

    private const string NotchPayHost = "api.notchpay.co";
    private const string TestPublicKeyPrefix = "pk_test.";
    private const string TestWebhookSecretPrefix = "hsk_test.";

    public ValidateOptionsResult Validate(string? name, PaymentOptions options) =>
        (SimulatorFailure(options) ?? NotchPayFailure(options.NotchPay)) is { } failure
            ? ValidateOptionsResult.Fail(failure)
            : ValidateOptionsResult.Success;

    private string? SimulatorFailure(PaymentOptions options)
    {
        if (!options.EnableSimulator)
        {
            return null;
        }

        if (!environment.IsDevelopment() && !environment.IsEnvironment("Test"))
        {
            return "Billing:Payments:EnableSimulator n'est accepté qu'en Development et Test.";
        }

        return options.SimulatorWebhookSecret is { } secret && secret.Length < MinSecretLength
            ? $"Billing:Payments:SimulatorWebhookSecret doit compter au moins {MinSecretLength} caractères."
            : null;
    }

    private string? NotchPayFailure(NotchPayOptions notchPay)
    {
        if (!Uri.TryCreate(notchPay.BaseUrl, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps)
        {
            return "Billing:Payments:NotchPay:BaseUrl doit être une adresse https.";
        }

        if (string.IsNullOrWhiteSpace(notchPay.PublicKey) != string.IsNullOrWhiteSpace(notchPay.WebhookSecret))
        {
            return "Billing:Payments:NotchPay demande PublicKey et WebhookSecret ensemble, ou aucune des deux.";
        }

        if (environment.IsProduction() && address.Host != NotchPayHost)
        {
            return $"Billing:Payments:NotchPay:BaseUrl doit viser {NotchPayHost} en Production.";
        }

        if (!notchPay.IsConfigured)
        {
            return null;
        }

        if (notchPay.PublicKey.Any(char.IsWhiteSpace) || notchPay.WebhookSecret.Any(char.IsWhiteSpace))
        {
            return "Billing:Payments:NotchPay : une clé contient une espace ou un saut de ligne.";
        }

        if (environment.IsStaging())
        {
            return null;
        }

        if (environment.IsProduction())
        {
            return StartsWithAny(notchPay.PublicKey, "pk.", "pk_live.") && StartsWithAny(notchPay.WebhookSecret, "hsk.", "hsk_live.")
                ? null
                : "Billing:Payments:NotchPay : en Production, PublicKey commence par pk. ou pk_live., WebhookSecret par hsk. ou hsk_live.";
        }

        return StartsWithAny(notchPay.PublicKey, TestPublicKeyPrefix) && StartsWithAny(notchPay.WebhookSecret, TestWebhookSecretPrefix)
            ? null
            : "Billing:Payments:NotchPay : seules des clés de test sont acceptées hors Production et Staging.";
    }

    private static bool StartsWithAny(string key, params string[] prefixes) => prefixes.Any(p => key.StartsWith(p, StringComparison.Ordinal));
}