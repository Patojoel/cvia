using CvIa.Application.Identity.Commands.RequestOtpCode;
using CvIa.Application.Identity.OtpDelivery;
using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.IssueSignInCode;

/// <summary>La première étape de la demande : limites, budget et écriture du code, sans envoi.</summary>
public sealed record IssueSignInCodeCommand(RequestOtpCodeCommand Request) : ICommand<IssuedOtpCode>
{
    public override string ToString() => nameof(IssueSignInCodeCommand);
}