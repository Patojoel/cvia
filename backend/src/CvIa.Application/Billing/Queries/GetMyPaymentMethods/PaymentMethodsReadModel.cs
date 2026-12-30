namespace CvIa.Application.Billing.Queries.GetMyPaymentMethods;

/// <summary>Les moyens de paiement ouverts dans le pays du compte, dans l'ordre d'affichage.</summary>
/// <param name="Methods">Codes : mtn_momo, orange_money, moov_money, wave ou free_money. Liste vide si rien n'est ouvert.</param>
public sealed record PaymentMethodsReadModel(IReadOnlyList<string> Methods);