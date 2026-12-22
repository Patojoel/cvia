using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.DeleteAccountWithGoogle;

/// <summary>
/// UC-010 R2 : la connexion Google qui vient d'avoir lieu doit être celle du compte Google lié (décision du user 2026-12-21 : une
/// connexion Google récente vaut confirmation ; ici, elle a lieu à l'instant). Puis la suppression est demandée, sans retour (R4).
/// </summary>
public sealed class DeleteAccountWithGoogleHandler(IGoogleIdentityProvider google, IUserRepository users, TimeProvider clock)
    : ICommandHandler<DeleteAccountWithGoogleCommand, DeleteAccountWithGoogleResponse>
{
    public async Task<DeleteAccountWithGoogleResponse> Handle(DeleteAccountWithGoogleCommand command, CancellationToken cancellationToken)
    {
        var user = await users.Get(command.UserId, cancellationToken);
        var identity = await google.ExchangeCode(command.AuthorizationCode, command.CodeVerifier, cancellationToken);
        user.EnsureGoogleConfirms(identity);

        var now = clock.GetUtcNow();
        user.RequestDeletion("google", now);
        await users.Save(user, cancellationToken);
        return new DeleteAccountWithGoogleResponse(user.Id, now + User.DeletionGracePeriod);
    }
}