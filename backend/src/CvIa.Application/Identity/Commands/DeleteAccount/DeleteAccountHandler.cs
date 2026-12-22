using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.Identity.Commands.DeleteAccount;

/// <summary>
/// UC-010 : vérifie le code de suppression du compte (R2, R3), puis la suppression est demandée, sans retour (R4). Dès cet instant
/// le compte ne se connecte plus et ses sessions ne se renouvellent plus (R5).
/// </summary>
public sealed class DeleteAccountHandler(
    IOneTimeCodeRepository codes,
    IUserRepository users,
    IIdentityHasher hasher,
    IIdGenerator ids,
    TimeProvider clock,
    OtpPolicy otpPolicy) : ICommandHandler<DeleteAccountCommand, DeleteAccountResponse>
{
    public async Task<DeleteAccountResponse> Handle(DeleteAccountCommand command, CancellationToken cancellationToken)
    {
        var user = await users.Get(command.UserId, cancellationToken);
        var phone = user.EnsureCanConfirmDeletionByCode();
        var fingerprint = hasher.Fingerprint(phone);
        var now = clock.GetUtcNow();
        var device = new DeviceId(command.DeviceId ?? ids.NewId());

        var code = await codes.LockAndLoadLatest(fingerprint, cancellationToken) ?? throw new OtpExpired();
        try
        {
            code.Verify(hasher.HashCode(fingerprint, command.Code), device, ids.NewId(), now, otpPolicy, user.Id, OneTimeCodePurpose.DeleteAccount);
        }
        catch (DomainError refusal) when (refusal is IRecordedRefusal)
        {
            await codes.Save(code, cancellationToken);
            throw;
        }

        await codes.Save(code, cancellationToken);
        user.RequestDeletion("sms", now);
        await users.Save(user, cancellationToken);
        return new DeleteAccountResponse(user.Id, now + User.DeletionGracePeriod);
    }
}