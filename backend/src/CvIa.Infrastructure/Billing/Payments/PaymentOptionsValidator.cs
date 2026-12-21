using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>Le simulateur confirme n'importe quel paiement : il n'existe qu'en Development et Test, et son secret doit être long.</summary>
internal sealed class PaymentOptionsValidator(IHostEnvironment environment) : IValidateOptions<PaymentOptions>
{
    public const int MinSecretLength = 32;

    public ValidateOptionsResult Validate(string? name, PaymentOptions options)
    {
        if (!options.EnableSimulator)
        {
            return ValidateOptionsResult.Success;
        }

        if (!environment.IsDevelopment() && !environment.IsEnvironment("Test"))
        {
            return ValidateOptionsResult.Fail("Billing:Payments:EnableSimulator n'est accepté qu'en Development et Test.");
        }

        return options.SimulatorWebhookSecret is { } secret && secret.Length < MinSecretLength
            ? ValidateOptionsResult.Fail($"Billing:Payments:SimulatorWebhookSecret doit compter au moins {MinSecretLength} caractères.")
            : ValidateOptionsResult.Success;
    }
}