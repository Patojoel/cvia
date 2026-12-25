using System.Globalization;

using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>UC-081 : les crédits de bienvenue d'un pays ont changé.</summary>
public sealed record WelcomeBonusSet(string CountryCode, int Before, int After, Guid? ActorId, DateTimeOffset OccurredAt)
    : IAdministrativeAction
{
    public string Action => "country.welcome_bonus_set";

    public string TargetId => CountryCode;

    public IReadOnlyList<AuditedChange> Changes =>
        [new("welcome_bonus_credits", Before.ToString(CultureInfo.InvariantCulture), After.ToString(CultureInfo.InvariantCulture))];

    public string? Reason => null;
}