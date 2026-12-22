using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.Identity.Commands.SignInWithOtp;

/// <summary>
/// UC-003 : vérifie le code, crée le compte la première fois, ouvre la session. Une seule transaction (exception validée).
/// </summary>
public sealed class SignInWithOtpHandler(
    IOneTimeCodeRepository codes,
    IUserRepository users,
    ISessionRepository sessions,
    IIdentityHasher hasher,
    IRefreshTokenGenerator refreshTokens,
    IAccessTokenIssuer accessTokens,
    IIdGenerator ids,
    TimeProvider clock,
    OtpPolicy otpPolicy,
    SessionPolicy sessionPolicy) : ICommandHandler<SignInWithOtpCommand, SignInWithOtpResponse>
{
    public async Task<SignInWithOtpResponse> Handle(SignInWithOtpCommand command, CancellationToken cancellationToken)
    {
        var phone = PhoneNumber.FromE164(command.PhoneNumber);
        var fingerprint = hasher.Fingerprint(phone);
        var now = clock.GetUtcNow();

        // Sans cookie d'appareil, l'identifiant est neuf : il ne peut pas rejouer un code déjà utilisé.
        var device = new DeviceId(command.DeviceId ?? ids.NewId());

        // Le verrou du numéro tient jusqu'à la fin de la transaction : deux vérifications passent l'une après l'autre.
        var code = await codes.LockAndLoadLatest(fingerprint, cancellationToken) ?? throw new OtpExpired();

        try
        {
            code.Verify(hasher.HashCode(fingerprint, command.Code), device, ids.NewId(), now, otpPolicy);
        }
        catch (DomainError refusal) when (refusal is IRecordedRefusal)
        {
            await codes.Save(code, cancellationToken);
            throw;
        }

        await codes.Save(code, cancellationToken);

        var user = await users.FindByPhone(phone, cancellationToken);
        if (user is null)
        {
            var context = code.ToSnapshot().Context;
            var consent = Consent.Give(context.TermsVersion, context.TermsVersion, now);
            user = User.RegisterWithPhone(
                ids.NewId(), phone, fingerprint, context.CountryCode, context.Language, consent, command.ReferralCode, now);
            await users.Save(user, cancellationToken);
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

        return new SignInWithOtpResponse(
            user.Id,
            user.Language.Code(),
            access.Value,
            access.ExpiresAt,
            refresh.Value,
            now + sessionPolicy.Lifetime);
    }
}