using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.Identity.Commands.AddPhoneNumber;

/// <summary>
/// UC-012 : vérifie le code d'ajout du compte (R4 à R6), puis le numéro devient celui du compte (R8).
/// Un numéro pris par un autre compte n'est refusé qu'après le bon code (R7) : la transaction est annulée, le code reste intact.
/// </summary>
public sealed class AddPhoneNumberHandler(
    IOneTimeCodeRepository codes,
    IUserRepository users,
    IIdentityHasher hasher,
    IIdGenerator ids,
    TimeProvider clock,
    OtpPolicy otpPolicy) : ICommandHandler<AddPhoneNumberCommand, AddPhoneNumberResponse>
{
    public async Task<AddPhoneNumberResponse> Handle(AddPhoneNumberCommand command, CancellationToken cancellationToken)
    {
        var phone = PhoneNumber.FromE164(command.PhoneNumber);
        var user = await users.Get(command.UserId, cancellationToken);
        var fingerprint = hasher.Fingerprint(phone);
        var now = clock.GetUtcNow();

        // Sans cookie d'appareil, l'identifiant est neuf : il ne correspond à aucun code.
        var device = new DeviceId(command.DeviceId ?? ids.NewId());

        // Le verrou du numéro tient jusqu'à la fin de la transaction : deux vérifications passent l'une après l'autre.
        var code = await codes.LockAndLoadLatest(fingerprint, cancellationToken) ?? throw new OtpExpired();

        try
        {
            code.Verify(hasher.HashCode(fingerprint, command.Code), device, ids.NewId(), now, otpPolicy, requestedBy: user.Id, OneTimeCodePurpose.AddPhoneNumber);
        }
        catch (DomainError refusal) when (refusal is IRecordedRefusal)
        {
            await codes.Save(code, cancellationToken);
            throw;
        }

        await codes.Save(code, cancellationToken);

        var owner = await users.FindByPhone(phone, cancellationToken);
        if (owner is not null && owner.Id != user.Id)
        {
            throw new PhoneNumberTaken();
        }

        var isAdded = user.AddVerifiedPhoneNumber(phone, fingerprint, now);
        if (isAdded)
        {
            await users.Save(user, cancellationToken);
        }

        return new AddPhoneNumberResponse(user.Id, isAdded);
    }
}