namespace CvIa.Application.Admin.Queries.GetCountryCreditPacks;

/// <summary>Les packs d'un pays et la version de ses réglages de recharge.</summary>
/// <param name="Currency">Code ISO 4217.</param>
/// <param name="Version">À renvoyer avec toute modification des réglages de recharge du pays.</param>
/// <param name="FeaturedPackId">Le pack mis en avant, ou <c>null</c>.</param>
/// <param name="Packs">Dans l'ordre des positions.</param>
public sealed record CountryCreditPacksReadModel(
    string Currency, int Version, Guid? FeaturedPackId, IReadOnlyList<AdminCreditPackReadModel> Packs);

/// <summary>Un pack vu par l'admin.</summary>
/// <param name="Id">Identifiant du pack.</param>
/// <param name="NameFr">Nom en français.</param>
/// <param name="NameEn">Nom en anglais.</param>
/// <param name="Credits">Crédits du pack.</param>
/// <param name="PriceMinor">Prix dans la plus petite unité de la devise.</param>
/// <param name="Position">Ordre d'affichage.</param>
/// <param name="IsOnSale">Proposé aux candidats.</param>
public sealed record AdminCreditPackReadModel(
    Guid Id, string NameFr, string NameEn, int Credits, long PriceMinor, int Position, bool IsOnSale);