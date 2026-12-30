using CvIa.Application.Identity.Commands.RequestAccountDeletionCode;
using CvIa.Application.Identity.OtpDelivery;
using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.IssueAccountDeletionCode;

public sealed class IssueAccountDeletionCodeHandler(
    IUserRepository users,
    ICountryRepository countries,
    IOneTimeCodeRepository codes,
    IIdentityHasher hasher,
    IOneTimeCodeGenerator generator,
    OtpSendBudget budget,
    IIdGenerator ids,
    TimeProvider clock,
    OtpPolicy policy,
    ConsentPolicy consentPolicy) : ICommandHandler<IssueAccountDeletionCodeCommand, IssuedOtpCode>
{
    public async Task<IssuedOtpCode> Handle(IssueAccountDeletionCodeCommand step, CancellationToken cancellationToken)
    {
        var command = step.Request;
        var user = await users.Get(command.UserId, cancellationToken);
        var phone = user.EnsureCanConfirmDeletionByCode();
        var country = await countries.Find(user.CountryCode, cancellationToken) ?? throw new CountryNotAvailable();
        country.EnsureChannel(command.Channel);

        var now = clock.GetUtcNow();
        var deviceIsNew = command.DeviceId is null;
        var device = new DeviceId(command.DeviceId ?? ids.NewId());
        var fingerprint = hasher.Fingerprint(phone);
        var history = await codes.LockAndLoadHistory(fingerprint, device, now - policy.HistoryDepth, cancellationToken);

        var code = generator.Generate();
        var oneTimeCode = OneTimeCodeIssuance.Issue(history, policy, now, new NewOneTimeCode(
            ids.NewId(),
            fingerprint,
            device,
            hasher.HashCode(fingerprint, code),
            new OneTimeCodeContext(user.CountryCode, command.Channel, user.Language, consentPolicy.CurrentTermsVersion, user.Id, OneTimeCodePurpose.DeleteAccount)));

        await budget.Ensure(user.CountryCode, isPriority: history.HasPriorityLeft(now), now, cancellationToken);

        await codes.Save(oneTimeCode, cancellationToken);

        return new IssuedOtpCode(
            oneTimeCode.Id, new OtpMessage(phone, command.Channel, code, user.Language, OneTimeCodePurpose.DeleteAccount),
            (int)policy.CodeLifetime.TotalSeconds, (int)policy.ResendDelay.TotalSeconds, device.Value, deviceIsNew);
    }
}