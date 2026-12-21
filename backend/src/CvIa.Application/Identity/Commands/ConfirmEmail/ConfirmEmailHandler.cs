using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.ConfirmEmail;

/// <summary>UC-009 : retrouve le compte par l'empreinte du jeton (C1, C2), contrôle que l'adresse n'est pas vérifiée ailleurs (C3), vérifie (C4).</summary>
public sealed class ConfirmEmailHandler(IUserRepository users, IIdentityHasher hasher, TimeProvider clock)
    : ICommandHandler<ConfirmEmailCommand, ConfirmEmailResponse>
{
    public async Task<ConfirmEmailResponse> Handle(ConfirmEmailCommand command, CancellationToken cancellationToken)
    {
        var user = await users.GetByEmailConfirmation(hasher.HashEmailToken(command.Token), cancellationToken);
        user.ConfirmEmail(clock.GetUtcNow());
        var address = user.ToSnapshot().Email!.Address;
        if (await users.EmailIsTaken(address, cancellationToken))
        {
            throw new EmailTaken();
        }

        await users.Save(user, cancellationToken);
        return new ConfirmEmailResponse(user.Id, address);
    }
}