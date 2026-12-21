using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity.Cookies;

/// <summary><c>Secure=false</c> sert à tester sur http (Safari, IP locale) : Development et Test seulement, jamais Staging ni Production.</summary>
internal sealed class IdentityCookiesOptionsValidator(IHostEnvironment environment) : IValidateOptions<IdentityCookiesOptions>
{
    public ValidateOptionsResult Validate(string? name, IdentityCookiesOptions options) =>
        options.Secure || environment.IsDevelopment() || environment.IsEnvironment("Test")
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Identity:Cookies:Secure = false n'est accepté qu'en Development et Test.");
}