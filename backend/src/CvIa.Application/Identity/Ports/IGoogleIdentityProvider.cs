using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Ports;

/// <summary>
/// Google OAuth « authorization code » avec PKCE. L'adapter réel parle à Google ; en Development et Test, sans identifiants,
/// un fake fait le même parcours sans quitter l'application.
/// </summary>
public interface IGoogleIdentityProvider
{
    /// <summary>L'adresse où envoyer le visiteur pour qu'il choisisse son compte Google.</summary>
    Uri AuthorizationUrl(string state, string codeChallenge);

    /// <summary>Échange le code contre l'identité attestée par Google. En panne ou code refusé : <c>GoogleSignInUnavailable</c>.</summary>
    Task<GoogleIdentity> ExchangeCode(string authorizationCode, string codeVerifier, CancellationToken cancellationToken);
}