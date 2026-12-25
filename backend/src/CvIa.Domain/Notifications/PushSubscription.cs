using CvIa.Domain.Notifications.Errors;

namespace CvIa.Domain.Notifications;

/// <summary>
/// Un navigateur qui accepte les notifications. <see cref="Endpoint"/> : l'adresse secrète que son service de notifications a donnée ; jamais
/// dans une réponse ni dans un log. Notre serveur l'appelle : seuls les services connus sont acceptés.
/// </summary>
public sealed record PushSubscription(Guid Id, Guid UserId, string Endpoint, DateTimeOffset CreatedAt)
{
    /// <summary>Au-delà, le plus ancien appareil est oublié.</summary>
    public const int MaxDevices = 5;

    public const int MaxEndpointLength = 1_000;

    /// <summary>Chrome, Edge sur Android, Samsung Internet et Opera.</summary>
    private const string Google = "fcm.googleapis.com";

    private static readonly string[] Domains = [".push.services.mozilla.com", ".push.apple.com", ".notify.windows.com"];

    public override string ToString() => $"{nameof(PushSubscription)} {Id}";

    public static PushSubscription Create(Guid id, Guid userId, string endpoint, DateTimeOffset now) =>
        IsPushService(endpoint) ? new PushSubscription(id, userId, endpoint, now) : throw new PushSubscriptionInvalid();

    private static bool IsPushService(string endpoint) =>
        endpoint is { Length: > 0 and <= MaxEndpointLength }
        && Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.IsDefaultPort
        && uri.UserInfo.Length == 0
        && (uri.Host == Google || Array.Exists(Domains, domain => uri.Host.EndsWith(domain, StringComparison.Ordinal)));
}

public interface IPushSubscriptionRepository
{
    /// <summary>Les plus anciennes d'abord.</summary>
    Task<IReadOnlyList<PushSubscription>> ListOfOwner(Guid userId, CancellationToken cancellationToken);

    /// <summary>Remplace celle de la même adresse, même sur un autre compte : un navigateur ne prévient que le dernier compte connecté.</summary>
    Task Save(PushSubscription subscription, CancellationToken cancellationToken);

    /// <summary>Sans effet si elle n'existe plus ou n'est pas à ce compte.</summary>
    Task Delete(Guid userId, Guid id, CancellationToken cancellationToken);
}