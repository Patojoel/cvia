using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.RequestAccountDeletionCode;

/// <summary>
/// UC-010 R1, R2, R3 : envoie sur le numéro du compte un code de suppression, lié au compte, dans la langue du compte (UC-007a R9).
/// Un compte sans numéro confirme par Google. Limites et blocage : ceux du numéro, communs avec la connexion.
/// </summary>
public sealed class RequestAccountDeletionCodeHandler(
    IUserRepository users,
    ICountryRepository countries,
    IOneTimeCodeRepository codes,
    IIdentityHasher hasher,
    IOneTimeCodeGenerator generator,
    IOtpSender sender,
    IIdGenerator ids,
    TimeProvider clock,
    OtpPolicy policy,
    ConsentPolicy consentPolicy) : ICommandHandler<RequestAccountDeletionCodeCommand, RequestAccountDeletionCodeResponse>
{
    public async Task<RequestAccountDeletionCodeResponse> Handle(RequestAccountDeletionCodeCommand command, CancellationToken cancellationToken)
    {
        var user = await users.Get(command.UserId, cancellationToken);
        var phone = user.EnsureCanConfirmDeletionByCode();
        var country = await countries.Find(user.CountryCode, cancellationToken) ?? throw new CountryNotAvailable();
        country.EnsureChannel(command.Channel);

        var now = clock.GetUtcNow();
        var deviceIsNew = command.DeviceId is null;
        var device = new DeviceId(command.DeviceId ?? ids.NewId());
        var fingerprint = hasher.Fingerprint(phone);
        var history = await codes.LockAndLoadHistory(fingerprint, device, now - policy.Window, cancellationToken);

        var code = generator.Generate();
        var oneTimeCode = OneTimeCodeIssuance.Issue(history, policy, now, new NewOneTimeCode(
            ids.NewId(),
            fingerprint,
            device,
            hasher.HashCode(fingerprint, code),
            new OneTimeCodeContext(user.CountryCode, command.Channel, user.Language, consentPolicy.CurrentTermsVersion, user.Id, OneTimeCodePurpose.DeleteAccount)));

        await sender.Send(new OtpMessage(phone, command.Channel, code, user.Language, OneTimeCodePurpose.DeleteAccount), cancellationToken);
        await codes.Save(oneTimeCode, cancellationToken);

        return new RequestAccountDeletionCodeResponse(
            command.Channel.Code(), (int)policy.CodeLifetime.TotalSeconds, (int)policy.ResendDelay.TotalSeconds, device.Value, deviceIsNew);
    }
}