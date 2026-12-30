using CvIa.Application.Identity.Commands.RequestPhoneNumberCode;
using CvIa.Application.Identity.OtpDelivery;
using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.IssuePhoneNumberCode;

public sealed class IssuePhoneNumberCodeHandler(
    IUserRepository users,
    ICountryRepository countries,
    IOneTimeCodeRepository codes,
    IIdentityHasher hasher,
    IOneTimeCodeGenerator generator,
    OtpSendBudget budget,
    IIdGenerator ids,
    TimeProvider clock,
    OtpPolicy policy,
    ConsentPolicy consentPolicy) : ICommandHandler<IssuePhoneNumberCodeCommand, IssuedOtpCode>
{
    public async Task<IssuedOtpCode> Handle(IssuePhoneNumberCodeCommand step, CancellationToken cancellationToken)
    {
        var command = step.Request;
        var user = await users.Get(command.UserId, cancellationToken);
        user.EnsureCanAddPhoneNumber();

        var country = await countries.Find(command.CountryCode, cancellationToken) ?? throw new CountryNotAvailable();
        country.EnsureAvailable();
        var phone = country.ParsePhoneNumber(command.NationalNumber);
        country.EnsureChannel(command.Channel);

        var now = clock.GetUtcNow();
        var deviceIsNew = command.DeviceId is null;
        var device = new DeviceId(command.DeviceId ?? ids.NewId());
        var fingerprint = hasher.Fingerprint(phone);

        // Le verrou du numéro tient jusqu'à la fin de la transaction : un double appui n'envoie qu'un code.
        var history = await codes.LockAndLoadHistory(fingerprint, device, now - policy.HistoryDepth, cancellationToken);

        var code = generator.Generate();
        // Aucune acceptation n'est demandée ici (Q4) : la version en vigueur remplit la colonne et n'est jamais relue (T1).
        var oneTimeCode = OneTimeCodeIssuance.Issue(history, policy, now, new NewOneTimeCode(
            ids.NewId(),
            fingerprint,
            device,
            hasher.HashCode(fingerprint, code),
            new OneTimeCodeContext(country.Code, command.Channel, user.Language, consentPolicy.CurrentTermsVersion, RequestedBy: user.Id, OneTimeCodePurpose.AddPhoneNumber)));

        await budget.Ensure(country.Code, isPriority: history.IsConfirmed(device, now) && history.HasPriorityLeft(now), now, cancellationToken);

        await codes.Save(oneTimeCode, cancellationToken);

        return new IssuedOtpCode(
            oneTimeCode.Id, new OtpMessage(phone, command.Channel, code, user.Language),
            (int)policy.CodeLifetime.TotalSeconds, (int)policy.ResendDelay.TotalSeconds, device.Value, deviceIsNew);
    }
}