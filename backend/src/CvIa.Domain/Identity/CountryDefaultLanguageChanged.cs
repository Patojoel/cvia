using CvIa.Domain.Shared;

namespace CvIa.Domain.Identity;

/// <summary>UC-081 : la langue par défaut d'un pays a changé.</summary>
public sealed record CountryDefaultLanguageChanged(
    string CountryCode, UiLanguage Before, UiLanguage After, Guid? ActorId, DateTimeOffset OccurredAt) : IAdministrativeAction
{
    public string Action => "country.default_language_set";

    public string TargetId => CountryCode;

    public IReadOnlyList<AuditedChange> Changes => [new("default_language", Before.Code(), After.Code())];

    public string? Reason => null;
}