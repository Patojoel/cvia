using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.PurgeDeletedAccount;

/// <summary>
/// UC-011 : efface le compte et tout ce qui lui appartient (R1, R2), une fois 30 jours écoulés depuis la demande. Déjà effacé, ou
/// pas encore dû : rien (R3). L'empreinte du numéro qui a reçu les crédits de bienvenue reste (UC-020 R1).
/// </summary>
public sealed class PurgeDeletedAccountHandler(IUserRepository users, TimeProvider clock)
    : ICommandHandler<PurgeDeletedAccountCommand, PurgeDeletedAccountResponse>
{
    public async Task<PurgeDeletedAccountResponse> Handle(PurgeDeletedAccountCommand command, CancellationToken cancellationToken)
    {
        var user = await users.Find(command.UserId, cancellationToken);
        if (user is null || !user.IsDueForPurge(clock.GetUtcNow()))
        {
            return new PurgeDeletedAccountResponse(command.UserId, IsPurged: false);
        }

        // Le journal garde la fin du rôle : la base efface la ligne en cascade, sans rien en dire (UC-071 R4).
        user.RevokeAdminRole(actorId: null, clock.GetUtcNow());
        await users.Remove(user, cancellationToken);
        return new PurgeDeletedAccountResponse(command.UserId, IsPurged: true);
    }
}