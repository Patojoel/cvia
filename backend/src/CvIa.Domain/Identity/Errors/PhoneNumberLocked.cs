using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Numéro bloqué (3 codes faux). Ne laisse aucune trace : le blocage se déduit des rejets déjà enregistrés.</summary>
public class PhoneNumberLocked(int retryAfterSeconds)
    : BusinessRuleViolation("PHONE_NUMBER_LOCKED", "Ce numéro est bloqué pour le moment.")
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;

    public override IReadOnlyDictionary<string, object> Details { get; } =
        new Dictionary<string, object> { ["retryAfterSeconds"] = retryAfterSeconds };
}