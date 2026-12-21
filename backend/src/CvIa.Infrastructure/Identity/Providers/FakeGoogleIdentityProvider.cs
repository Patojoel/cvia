using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Identity.Options;

using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Identity.Providers;

/// <summary>
/// Development et Test sans identifiants Google : le « consentement Google » est une redirection immédiate vers le retour,
/// et l'identité est toujours la même (un compte de démo).
/// </summary>
internal sealed class FakeGoogleIdentityProvider(IOptions<GoogleOptions> options) : IGoogleIdentityProvider
{
    public const string FakeCode = "fake";

    public Uri AuthorizationUrl(string state, string codeChallenge) =>
        new($"{options.Value.RedirectUri}?code={FakeCode}&state={Uri.EscapeDataString(state)}");

    public Task<GoogleIdentity> ExchangeCode(string authorizationCode, string codeVerifier, CancellationToken cancellationToken) =>
        authorizationCode == FakeCode
            ? Task.FromResult(new GoogleIdentity("fake-google-demo", "demo.google@cvia.local", EmailIsVerified: true))
            : throw new GoogleSignInUnavailable();
}