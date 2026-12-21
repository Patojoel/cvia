namespace CvIa.Application.Identity.Ports;

/// <summary>Envoie l'e-mail de confirmation (UC-008). En panne : lève <c>EmailDeliveryFailed</c>, la transaction est annulée.</summary>
public interface IEmailSender
{
    Task Send(EmailConfirmationMessage message, CancellationToken cancellationToken);
}