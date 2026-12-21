using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>Un numéro vient d'être prouvé par un code. L'empreinte (base64) dit « une fois par numéro » à <c>Billing</c> ; jamais le numéro.</summary>
public sealed record PhoneNumberVerified(Guid UserId, string PhoneNumberFingerprint, DateTimeOffset OccurredAt) : IIntegrationEvent
{
    public const string EventType = "identity.phone_number_verified";

    public string Type => EventType;
}