using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.DeleteAccountWithGoogle;

/// <summary>UC-010 R2 : un compte sans numéro confirme sa suppression en repassant par Google, à l'instant.</summary>
public sealed record DeleteAccountWithGoogleCommand(Guid UserId, string AuthorizationCode, string CodeVerifier) : ICommand<DeleteAccountWithGoogleResponse>
{
    public override string ToString() => nameof(DeleteAccountWithGoogleCommand);
}