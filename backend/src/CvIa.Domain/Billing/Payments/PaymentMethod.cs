namespace CvIa.Domain.Billing.Payments;

/// <summary>Un moyen de paiement. Ceux qui sont ouverts dans un pays sont un réglage en base (UC-023 R4).</summary>
public enum PaymentMethod
{
    MtnMomo,
    OrangeMoney,
    MoovMoney,
    Wave,
    FreeMoney,
}