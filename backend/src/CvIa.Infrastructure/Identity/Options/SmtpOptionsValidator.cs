using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Identity.Options;

/// <summary>Codes, liens et CV passent par ce serveur : hors du développement et des tests, la connexion est chiffrée.</summary>
internal sealed class SmtpOptionsValidator(IHostEnvironment environment) : IValidateOptions<SmtpOptions>
{
    public ValidateOptionsResult Validate(string? name, SmtpOptions options) =>
        options.UseTls || environment.IsDevelopment() || environment.IsEnvironment("Test")
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Smtp:UseTls doit être activé hors du développement et des tests.");
}