namespace CvIa.Domain.Billing.Payments;

/// <summary>Les codes des moyens de paiement : écrits en base et renvoyés au front, un contrat qui ne se renomme pas.</summary>
public static class PaymentMethodCodes
{
    public const string MtnMomo = "mtn_momo";
    public const string OrangeMoney = "orange_money";
    public const string MoovMoney = "moov_money";
    public const string Wave = "wave";
    public const string FreeMoney = "free_money";

    private static readonly Dictionary<PaymentMethod, string> Codes = new()
    {
        [PaymentMethod.MtnMomo] = MtnMomo,
        [PaymentMethod.OrangeMoney] = OrangeMoney,
        [PaymentMethod.MoovMoney] = MoovMoney,
        [PaymentMethod.Wave] = Wave,
        [PaymentMethod.FreeMoney] = FreeMoney,
    };

    public static IReadOnlyCollection<string> All => Codes.Values;

    public static string Of(PaymentMethod method) =>
        Codes.TryGetValue(method, out var code) ? code : throw new ArgumentOutOfRangeException(nameof(method), method, null);

    public static bool TryParse(string? code, out PaymentMethod method)
    {
        foreach (var (known, itsCode) in Codes)
        {
            if (itsCode == code)
            {
                method = known;
                return true;
            }
        }

        method = default;
        return false;
    }
}