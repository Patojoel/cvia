namespace CvIa.Domain.Billing.Payments;

/// <summary>Les codes des moyens de paiement : écrits en base et renvoyés au front, un contrat qui ne se renomme pas.</summary>
public static class PaymentMethodCodes
{
    public const string MtnMomo = "mtn_momo";
    public const string OrangeMoney = "orange_money";

    public static string Of(PaymentMethod method) => method switch
    {
        PaymentMethod.MtnMomo => MtnMomo,
        PaymentMethod.OrangeMoney => OrangeMoney,
        _ => throw new ArgumentOutOfRangeException(nameof(method), method, null),
    };

    public static bool TryParse(string? code, out PaymentMethod method)
    {
        switch (code)
        {
            case MtnMomo:
                method = PaymentMethod.MtnMomo;
                return true;
            case OrangeMoney:
                method = PaymentMethod.OrangeMoney;
                return true;
            default:
                method = default;
                return false;
        }
    }
}