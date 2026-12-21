using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>Un compte vient d'être créé. Ni numéro ni e-mail : seulement ce dont les abonnés ont besoin.</summary>
public sealed record UserRegistered(
    Guid UserId,
    string CountryCode,
    string UiLanguage,
    string SignUpMethod,
    string? ReferralCode,
    DateTimeOffset OccurredAt) : IIntegrationEvent
{
    public const string EventType = "identity.user_registered";

    public string Type => EventType;
}