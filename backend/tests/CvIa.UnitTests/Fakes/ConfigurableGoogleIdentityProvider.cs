using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.UnitTests.Fakes;

/// <summary>L'identité renvoyée est choisie par le test ; <see cref="IsDown"/> simule une panne de Google.</summary>
internal sealed class ConfigurableGoogleIdentityProvider : IGoogleIdentityProvider
{
    public GoogleIdentity Identity { get; set; } = new("google-sub-1", "awa@gmail.com", EmailIsVerified: true);

    public bool IsDown { get; set; }

    public List<(string Code, string Verifier)> Exchanges { get; } = [];

    public Uri AuthorizationUrl(string state, string codeChallenge) => new($"https://google.test/auth?state={state}&challenge={codeChallenge}");

    public Task<GoogleIdentity> ExchangeCode(string authorizationCode, string codeVerifier, CancellationToken cancellationToken)
    {
        Exchanges.Add((authorizationCode, codeVerifier));
        return IsDown ? throw new GoogleSignInUnavailable() : Task.FromResult(Identity);
    }
}