using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>
/// Un numéro vient d'être prouvé par un code. L'empreinte (base64) dit « une fois par numéro » à <c>Billing</c> ; jamais le numéro.
/// Le pays est celui du compte : il règle le nombre de crédits de bienvenue (UC-020 R3).
/// </summary>
public sealed record PhoneNumberVerified(Guid UserId, string PhoneNumberFingerprint, string CountryCode, DateTimeOffset OccurredAt) : IIntegrationEvent
{
    public const string EventType = "identity.phone_number_verified";

    public string Type => EventType;
}