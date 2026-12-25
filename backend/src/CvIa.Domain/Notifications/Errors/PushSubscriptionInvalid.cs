using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Notifications.Errors;

/// <summary>L'adresse donnée n'est pas celle d'un service de notifications d'un navigateur connu.</summary>
public sealed class PushSubscriptionInvalid()
    : BusinessRuleViolation("PUSH_SUBSCRIPTION_INVALID", "Ce navigateur ne peut pas recevoir de notifications.");