using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.SignInWithGoogle;

/// <summary>
/// UC-004 : échange le code avec Google, crée le compte la première fois, ouvre la session. Une seule transaction (exception validée).
/// Un compte déjà lié à cet identifiant Google ne demande ni conditions ni pays : seule la création les contrôle.
/// </summary>
public sealed class SignInWithGoogleHandler(
    IGoogleIdentityProvider google,
    ICountryRepository countries,
    IUserRepository users,
    ISessionRepository sessions,
    IRefreshTokenGenerator refreshTokens,
    IAccessTokenIssuer accessTokens,
    IIdGenerator ids,
    TimeProvider clock,
    ConsentPolicy consentPolicy,
    SessionPolicy sessionPolicy) : ICommandHandler<SignInWithGoogleCommand, SignInWithGoogleResponse>
{
    public async Task<SignInWithGoogleResponse> Handle(SignInWithGoogleCommand command, CancellationToken cancellationToken)
    {
        var identity = await google.ExchangeCode(command.AuthorizationCode, command.CodeVerifier, cancellationToken);
        var now = clock.GetUtcNow();

        var user = await users.FindByGoogleId(identity.GoogleId, cancellationToken);
        if (user is null)
        {
            user = await Register(command, identity, now, cancellationToken);
        }
        else
        {
            // UC-010 R5 : un compte en cours de suppression ne se connecte plus.
            user.EnsureNotBeingDeleted();
        }

        var refresh = refreshTokens.New();
        var session = Session.Open(ids.NewId(), user.Id, ids.NewId(), refresh.Hash, now, sessionPolicy);
        await sessions.Save(session, cancellationToken);
        var access = accessTokens.Issue(user.Id, now);

        return new SignInWithGoogleResponse(user.Id, access.Value, access.ExpiresAt, refresh.Value, now + sessionPolicy.Lifetime);
    }

    private async Task<User> Register(
        SignInWithGoogleCommand command, GoogleIdentity identity, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var consent = Consent.Give(command.TermsVersion, consentPolicy.CurrentTermsVersion, now);
        var country = await countries.Find(command.CountryCode, cancellationToken) ?? throw new CountryNotAvailable();
        country.EnsureAvailable();

        var user = User.RegisterWithGoogle(
            ids.NewId(), identity, country.Code, IdentityCodes.ParseLanguage(command.UiLanguage), consent, command.ReferralCode, now);
        if (await users.EmailIsTaken(identity.NormalizedEmail, cancellationToken))
        {
            throw new EmailAlreadyUsed();
        }

        await users.Save(user, cancellationToken);
        return user;
    }
}