using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.LinkGoogle;

/// <summary>UC-013 : le compte connecté lie son compte Google, au retour de Google.</summary>
public sealed record LinkGoogleCommand(Guid UserId, string AuthorizationCode, string CodeVerifier) : ICommand<LinkGoogleResponse>
{
    public override string ToString() => nameof(LinkGoogleCommand);
}