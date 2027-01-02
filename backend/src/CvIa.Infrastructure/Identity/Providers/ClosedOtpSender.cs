using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Infrastructure.Identity.Providers;

/// <summary>UC-111 R9 : aucun code ne part, tant que WhatsApp n'est pas branché. Le refus retire le code déjà écrit (UC-002 R11).</summary>
internal sealed class ClosedOtpSender : IOtpSender
{
    public Task Send(OtpMessage message, CancellationToken cancellationToken) => throw new OtpSendingClosed();
}