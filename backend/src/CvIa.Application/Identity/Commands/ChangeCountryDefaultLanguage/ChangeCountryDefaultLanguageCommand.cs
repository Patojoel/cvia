using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Identity.Commands.ChangeCountryDefaultLanguage;

/// <summary>UC-081 : la langue par défaut d'un pays.</summary>
public sealed record ChangeCountryDefaultLanguageCommand(Guid AdminId, string CountryCode, UiLanguage Language, int Version) : ICommand<ChangeCountryDefaultLanguageResponse>;