using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Ports;

/// <summary>Envoie un code OTP par SMS ou WhatsApp. Lève <c>OtpDeliveryFailed</c> seulement si le message n'est certainement pas parti ; dans le doute, rend la main.</summary>
public interface IOtpSender
{
    Task Send(OtpMessage message, CancellationToken cancellationToken);
}