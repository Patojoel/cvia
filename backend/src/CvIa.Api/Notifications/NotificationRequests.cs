using System.ComponentModel.DataAnnotations;

using CvIa.Domain.Notifications;

namespace CvIa.Api.Notifications;

/// <summary>Le navigateur à prévenir : l'adresse donnée par <c>pushManager.subscribe()</c>. Ses clés de chiffrement ne servent pas (message vide).</summary>
public sealed record SavePushSubscriptionRequest
{
    [Required]
    [MaxLength(PushSubscription.MaxEndpointLength)]
    public required string Endpoint { get; init; }

    /// <summary>L'adresse est un secret : elle ne s'écrit dans aucun log.</summary>
    public override string ToString() => nameof(SavePushSubscriptionRequest);
}

/// <summary>UC-104 : recevoir ou non un rappel 2 jours avant une date limite.</summary>
public sealed record SetDeadlineRemindersRequest
{
    [Required]
    public required bool RemindsDeadlines { get; init; }
}