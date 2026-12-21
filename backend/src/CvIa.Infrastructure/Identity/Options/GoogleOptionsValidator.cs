using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>Adresse de retour valide (https en Production) ; sans identifiants Google, seuls Development et Test démarrent (fake).</summary>
internal sealed class GoogleOptionsValidator(IHostEnvironment environment) : IValidateOptions<GoogleOptions>
{
    public ValidateOptionsResult Validate(string? name, GoogleOptions options)
    {
        if (!Uri.TryCreate(options.RedirectUri, UriKind.Absolute, out var redirect) || redirect.Scheme is not ("http" or "https"))
        {
            return ValidateOptionsResult.Fail("Google:RedirectUri doit être une adresse absolue http(s).");
        }

        if (environment.IsProduction() && redirect.Scheme != Uri.UriSchemeHttps)
        {
            return ValidateOptionsResult.Fail("Google:RedirectUri doit commencer par https:// en Production.");
        }

        var mayUseFake = environment.IsDevelopment() || environment.IsEnvironment("Test");
        return options.HasCredentials || mayUseFake
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Google:ClientId et Google:ClientSecret sont requis hors Development et Test (le fake y est refusé).");
    }
}