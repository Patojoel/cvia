using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.RequestPhoneNumberCode;

/// <summary>
/// UC-012 : envoie un code d'ajout, lié au compte qui le demande (R6), dans la langue du compte (R9).
/// Les limites et le blocage sont ceux du numéro, communs avec la connexion (R3, Q3).
/// </summary>
public sealed class RequestPhoneNumberCodeHandler(
    IUserRepository users,
    ICountryRepository countries,
    IOneTimeCodeRepository codes,
    IIdentityHasher hasher,
    IOneTimeCodeGenerator generator,
    IOtpSender sender,
    IIdGenerator ids,
    TimeProvider clock,
    OtpPolicy policy,
    ConsentPolicy consentPolicy) : ICommandHandler<RequestPhoneNumberCodeCommand, RequestPhoneNumberCodeResponse>
{
    public async Task<RequestPhoneNumberCodeResponse> Handle(RequestPhoneNumberCodeCommand command, CancellationToken cancellationToken)
    {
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
        var history = await codes.LockAndLoadHistory(fingerprint, device, now - policy.Window, cancellationToken);

        var code = generator.Generate();
        // Aucune acceptation n'est demandée ici (Q4) : la version en vigueur remplit la colonne et n'est jamais relue (T1).
        var oneTimeCode = OneTimeCodeIssuance.Issue(history, policy, now, new NewOneTimeCode(
            ids.NewId(),
            fingerprint,
            device,
            hasher.HashCode(fingerprint, code),
            new OneTimeCodeContext(country.Code, command.Channel, user.Language, consentPolicy.CurrentTermsVersion, RequestedBy: user.Id, OneTimeCodePurpose.AddPhoneNumber)));

        // Envoi avant l'écriture : s'il échoue (R11), rien n'est gardé ni compté.
        await sender.Send(new OtpMessage(phone, command.Channel, code, user.Language), cancellationToken);
        await codes.Save(oneTimeCode, cancellationToken);

        return new RequestPhoneNumberCodeResponse(
            command.Channel.Code(),
            (int)policy.CodeLifetime.TotalSeconds,
            (int)policy.ResendDelay.TotalSeconds,
            device.Value,
            deviceIsNew);
    }
}