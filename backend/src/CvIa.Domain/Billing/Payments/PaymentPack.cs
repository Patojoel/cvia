namespace CvIa.Domain.Billing.Payments;

/// <summary>Le pack tel qu'il est payé : relu en base à la création du paiement, puis figé (UC-023 R2, R3).</summary>
public sealed record PaymentPack
{
    public PaymentPack(Guid packId, int credits, long amountMinor, string currency)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(packId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(credits);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountMinor);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        PackId = packId;
        Credits = credits;
        AmountMinor = amountMinor;
        Currency = currency;
    }

    public Guid PackId { get; }

    public int Credits { get; }

    /// <summary>Prix dans la plus petite unité de la devise (ISO 4217).</summary>
    public long AmountMinor { get; }

    public string Currency { get; }
}