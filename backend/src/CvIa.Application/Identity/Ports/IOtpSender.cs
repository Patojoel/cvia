using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Ports;

/// <summary>Envoie un code OTP par SMS ou WhatsApp. En panne : lève <c>OtpDeliveryFailed</c>, la transaction est annulée.</summary>
public interface IOtpSender
{
    Task Send(OtpMessage message, CancellationToken cancellationToken);
}