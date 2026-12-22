using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Identity.Commands.LinkGoogle;

/// <summary>
/// UC-013 : lie le compte Google attesté (R1). Un compte n'a qu'un compte Google (R2) ; un compte Google déjà pris par un autre compte est
/// refusé, sans fusion (R3). L'e-mail du compte ne change pas (R4).
/// </summary>
public sealed class LinkGoogleHandler(IGoogleIdentityProvider google, IUserRepository users, TimeProvider clock)
    : ICommandHandler<LinkGoogleCommand, LinkGoogleResponse>
{
    public async Task<LinkGoogleResponse> Handle(LinkGoogleCommand command, CancellationToken cancellationToken)
    {
        var user = await users.Get(command.UserId, cancellationToken);
        user.EnsureNotBeingDeleted();
        var identity = await google.ExchangeCode(command.AuthorizationCode, command.CodeVerifier, cancellationToken);

        var owner = await users.FindByGoogleId(identity.GoogleId, cancellationToken);
        if (owner is not null && owner.Id != user.Id)
        {
            throw new GoogleAccountTaken();
        }

        var linked = user.LinkGoogle(identity, clock.GetUtcNow());
        if (linked)
        {
            await users.Save(user, cancellationToken);
        }

        return new LinkGoogleResponse(user.Id, linked);
    }
}