namespace CvIa.Application.Notifications.Ports;

public enum PushDelivery
{
    Sent,

    /// <summary>Le navigateur ne veut plus de notifications : son adresse ne servira plus.</summary>
    Gone,

    Failed,
}

/// <summary>Une notification sans contenu : le téléphone affiche un texte général, rien de personnel ne passe par le service du navigateur.</summary>
public interface INoticePush
{
    /// <summary>La clé publique que le navigateur demande pour s'abonner ; <c>null</c> si les notifications ne sont pas branchées.</summary>
    string? PublicKey { get; }

    Task<PushDelivery> Send(string endpoint, CancellationToken cancellationToken);
}