using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>
/// Le fournisseur Smtp (Mailpit) n'existe qu'en Development et Test : tout autre environnement, Staging compris,
/// refuse de démarrer tant qu'aucun vrai fournisseur de SMS n'est branché.
/// </summary>
internal sealed class OtpOptionsValidator(IHostEnvironment environment) : IValidateOptions<OtpOptions>
{
    public ValidateOptionsResult Validate(string? name, OtpOptions options)
    {
        if (options.Sender != OtpOptions.SmtpSender)
        {
            return ValidateOptionsResult.Fail($"Identity:Otp:Sender doit valoir '{OtpOptions.SmtpSender}' (seul fournisseur connu).");
        }

        if (!environment.IsDevelopment() && !environment.IsEnvironment("Test"))
        {
            return ValidateOptionsResult.Fail("Identity:Otp:Sender = Smtp n'est accepté qu'en Development et Test : aucun fournisseur de SMS réel n'est branché.");
        }

        // Le blocage se calcule depuis le dernier rejet : un code qui vit plus longtemps que le blocage le contournerait.
        if (options.CodeLifetimeSeconds >= options.LockoutMinutes * 60)
        {
            return ValidateOptionsResult.Fail("Identity:Otp:LockoutMinutes doit durer plus longtemps que CodeLifetimeSeconds.");
        }

        return options.MaxCodesPerNumberAndDevice > options.MaxCodesPerNumber
            ? ValidateOptionsResult.Fail("Identity:Otp:MaxCodesPerNumberAndDevice ne peut pas dépasser MaxCodesPerNumber.")
            : ValidateOptionsResult.Success;
    }
}