using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.RevokeAdminRole;

public sealed class RevokeAdminRoleHandler(IUserRepository users, TimeProvider clock) : ICommandHandler<RevokeAdminRoleCommand, RevokeAdminRoleResponse>
{
    public async Task<RevokeAdminRoleResponse> Handle(RevokeAdminRoleCommand command, CancellationToken cancellationToken)
    {
        var userId = command.UserId
            ?? (await users.FindByPhone(PhoneNumber.FromE164(command.PhoneNumber ?? ""), cancellationToken))?.Id
            ?? throw new UserNotFound();
        var user = await users.Get(userId, cancellationToken);
        var isRevoked = user.RevokeAdminRole(actorId: null, clock.GetUtcNow());
        await users.Save(user, cancellationToken);
        return new RevokeAdminRoleResponse(user.Id, isRevoked);
    }
}