using CvIa.Application.Identity.Commands.RequestPhoneNumberCode;
using CvIa.Application.Identity.OtpDelivery;
using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.IssuePhoneNumberCode;

/// <summary>La première étape de la demande : limites, budget et écriture du code, sans envoi.</summary>
public sealed record IssuePhoneNumberCodeCommand(RequestPhoneNumberCodeCommand Request) : ICommand<IssuedOtpCode>
{
    public override string ToString() => nameof(IssuePhoneNumberCodeCommand);
}