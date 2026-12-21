using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>Empêche de démarrer en Production tant qu'aucun vrai fournisseur de SMS n'existe.</summary>
internal sealed class OtpOptionsValidator(IHostEnvironment environment) : IValidateOptions<OtpOptions>
{
    public ValidateOptionsResult Validate(string? name, OtpOptions options)
    {
        if (options.Sender != OtpOptions.SmtpSender)
        {
            return ValidateOptionsResult.Fail($"Identity:Otp:Sender doit valoir '{OtpOptions.SmtpSender}' (seul fournisseur connu).");
        }

        return environment.IsProduction()
            ? ValidateOptionsResult.Fail("Identity:Otp:Sender = Smtp est refusé en Production : aucun fournisseur de SMS réel n'est branché.")
            : ValidateOptionsResult.Success;
    }
}