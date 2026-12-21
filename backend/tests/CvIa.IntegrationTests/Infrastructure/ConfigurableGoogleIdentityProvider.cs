using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>L'identité renvoyée est choisie par le test ; <see cref="IsDown"/> simule une panne de Google.</summary>
public sealed class ConfigurableGoogleIdentityProvider : IGoogleIdentityProvider
{
    public GoogleIdentity Identity { get; set; } = new("google-sub-1", "awa@gmail.com", EmailIsVerified: true);

    public bool IsDown { get; set; }

    public Uri AuthorizationUrl(string state, string codeChallenge) =>
        new($"{CvIaApiFactory.GoogleRedirectUri}?code=any-code&state={Uri.EscapeDataString(state)}");

    public Task<GoogleIdentity> ExchangeCode(string authorizationCode, string codeVerifier, CancellationToken cancellationToken) =>
        IsDown ? throw new GoogleSignInUnavailable() : Task.FromResult(Identity);
}