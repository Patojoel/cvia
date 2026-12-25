namespace CvIa.Application.Admin.Queries.ListCountrySettings;

/// <summary>Les réglages des pays, dans l'ordre des codes.</summary>
public sealed record CountrySettingsReadModel(IReadOnlyList<CountrySettingsRow> Countries);

/// <summary>Un pays. Les champs de recharge sont <c>null</c> si le pays n'en a pas.</summary>
/// <param name="Code">Code ISO du pays.</param>
/// <param name="IsActive">Ouvert aux inscriptions.</param>
/// <param name="DefaultLanguage"><c>fr</c> ou <c>en</c>.</param>
/// <param name="LanguageVersion">À renvoyer pour changer la langue.</param>
/// <param name="Currency">Devise, en lecture seule (R1).</param>
/// <param name="WelcomeBonusCredits">Crédits offerts à un numéro vérifié.</param>
/// <param name="BillingVersion">À renvoyer pour changer les crédits de bienvenue.</param>
/// <param name="MinorPerUsd">Unités mineures de la devise pour 1 USD.</param>
/// <param name="RateVersion">À renvoyer pour changer le taux (0 s'il n'y en a pas encore).</param>
public sealed record CountrySettingsRow(
    string Code,
    bool IsActive,
    string DefaultLanguage,
    int LanguageVersion,
    string? Currency,
    int? WelcomeBonusCredits,
    int? BillingVersion,
    long? MinorPerUsd,
    int? RateVersion);