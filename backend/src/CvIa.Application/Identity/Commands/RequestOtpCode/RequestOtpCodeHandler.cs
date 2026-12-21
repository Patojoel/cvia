using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.RequestOtpCode;

public sealed class RequestOtpCodeHandler(
    ICountryRepository countries,
    IOneTimeCodeRepository codes,
    IIdentityHasher hasher,
    IOneTimeCodeGenerator generator,
    IOtpSender sender,
    IIdGenerator ids,
    TimeProvider clock,
    OtpPolicy policy,
    ConsentPolicy consentPolicy) : ICommandHandler<RequestOtpCodeCommand, RequestOtpCodeResponse>
{
    public async Task<RequestOtpCodeResponse> Handle(RequestOtpCodeCommand command, CancellationToken cancellationToken)
    {
        var country = await countries.Find(command.CountryCode, cancellationToken) ?? throw new CountryNotAvailable();
        country.EnsureAvailable();
        var phone = country.ParsePhoneNumber(command.NationalNumber);
        country.EnsureChannel(command.Channel);

        var now = clock.GetUtcNow();
        var consent = Consent.Give(command.TermsVersion, consentPolicy.CurrentTermsVersion, now);

        var deviceIsNew = command.DeviceId is null;
        var device = new DeviceId(command.DeviceId ?? ids.NewId());
        var fingerprint = hasher.Fingerprint(phone);

        // Le verrou du numéro tient jusqu'à la fin de la transaction : un double appui n'envoie qu'un code.
        var history = await codes.LockAndLoadHistory(fingerprint, device, now - policy.Window, cancellationToken);

        var code = generator.Generate();
        var oneTimeCode = OneTimeCodeIssuance.Issue(history, policy, now, new NewOneTimeCode(
            ids.NewId(),
            fingerprint,
            device,
            hasher.HashCode(fingerprint, code),
            new OneTimeCodeContext(country.Code, command.Channel, command.Language, consent.TermsVersion)));

        // Envoi avant l'écriture : s'il échoue (R11), rien n'est gardé ni compté.
        await sender.Send(new OtpMessage(phone, command.Channel, code, command.Language), cancellationToken);
        await codes.Save(oneTimeCode, cancellationToken);

        return new RequestOtpCodeResponse(
            command.Channel.Code(),
            (int)policy.CodeLifetime.TotalSeconds,
            (int)policy.ResendDelay.TotalSeconds,
            device.Value,
            deviceIsNew);
    }
}