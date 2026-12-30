namespace CvIa.Application.Admin.Queries.GetCountryPaymentMethods;

/// <summary>Les moyens de paiement d'un pays.</summary>
/// <param name="Version">À renvoyer avec toute modification des réglages de recharge du pays.</param>
/// <param name="Methods">Dans l'ordre d'affichage.</param>
public sealed record CountryPaymentMethodsReadModel(int Version, IReadOnlyList<AdminPaymentMethodReadModel> Methods);

/// <summary>Un moyen de paiement vu par l'admin.</summary>
/// <param name="Method">Code : mtn_momo, orange_money, moov_money, wave ou free_money.</param>
/// <param name="Provider">Fournisseur qui l'encaisse.</param>
/// <param name="Position">Ordre d'affichage.</param>
/// <param name="IsOpen">Proposé aux candidats.</param>
public sealed record AdminPaymentMethodReadModel(string Method, string Provider, int Position, bool IsOpen);