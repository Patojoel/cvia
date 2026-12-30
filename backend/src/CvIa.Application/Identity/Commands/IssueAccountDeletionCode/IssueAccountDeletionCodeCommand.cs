using CvIa.Application.Identity.Commands.RequestAccountDeletionCode;
using CvIa.Application.Identity.OtpDelivery;
using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.IssueAccountDeletionCode;

/// <summary>La première étape de la demande : limites, budget et écriture du code, sans envoi.</summary>
public sealed record IssueAccountDeletionCodeCommand(RequestAccountDeletionCodeCommand Request) : ICommand<IssuedOtpCode>
{
    public override string ToString() => nameof(IssueAccountDeletionCodeCommand);
}