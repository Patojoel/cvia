namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>Un moyen de paiement ouvert dans un pays, et le fournisseur qui l'encaisse (UC-023 R4). Donnée de référence.</summary>
internal sealed class PaymentMethodRecord
{
    public string CountryCode { get; set; } = "";

    /// <summary>mtn_momo ou orange_money.</summary>
    public string Method { get; set; } = "";

    /// <summary>Nom stable du fournisseur (ex. <c>simulator</c>).</summary>
    public string Provider { get; set; } = "";

    public short Position { get; set; }

    /// <summary>UC-080 : fermé, il n'est plus proposé.</summary>
    public bool IsOpen { get; set; }
}

/// <summary>L'achat d'un pack, figé à sa création (UC-023 R3). Racine de l'agrégat <c>Payment</c>.</summary>
internal sealed class PaymentRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PackId { get; set; }
    public int Credits { get; set; }

    /// <summary>Prix figé, dans la plus petite unité de la devise.</summary>
    public long AmountMinor { get; set; }

    /// <summary>Code ISO 4217.</summary>
    public string Currency { get; set; } = "";

    public int Version { get; set; }
}

/// <summary>L'intention « payé » d'un paiement : une seule, insérée à la création.</summary>
internal sealed class PaymentStateRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PaymentId { get; set; }
    public string Step { get; set; } = "";
    public DateTimeOffset RequestedAt { get; set; }
}

/// <summary>L'encaissement demandé pour cette intention (1-1 avec <see cref="PaymentStateRecord"/>), écrit avant son lancement (I1).</summary>
internal sealed class PaymentCollectionRecord
{
    public Guid StateId { get; set; }
    public Guid UserId { get; set; }
    public string Provider { get; set; } = "";
    public string Method { get; set; } = "";
    public string IdempotencyKey { get; set; } = "";
}

/// <summary>UC-023 R15 : ce paiement a sollicité ce numéro, connu par son empreinte seule. Effacé au bout d'une heure.</summary>
internal sealed class PayerRequestRecord
{
    public Guid PaymentId { get; set; }
    public Guid UserId { get; set; }
    public byte[] PayerFingerprint { get; set; } = [];
    public DateTimeOffset RequestedAt { get; set; }
}

/// <summary>Le lancement chez le fournisseur : sa référence, insérée une fois, après l'enregistrement du paiement (UC-023 I1).</summary>
internal sealed class PaymentLaunchRecord
{
    public Guid StateId { get; set; }
    public Guid UserId { get; set; }
    public string Provider { get; set; } = "";
    public string ProviderRef { get; set; } = "";
}

/// <summary>La fin d'une intention : confirmée ou refusée, insérée une fois (UC-023 R10).</summary>
internal sealed class PaymentCompletedStepRecord
{
    public Guid StateId { get; set; }
    public Guid UserId { get; set; }
    public Guid PaymentId { get; set; }
    public string Step { get; set; } = "";

    /// <summary>confirmed ou rejected.</summary>
    public string Outcome { get; set; } = "";

    /// <summary>Qui a apporté la réponse (ex. <c>provider:simulator</c>).</summary>
    public string CompletedBy { get; set; } = "";

    public DateTimeOffset CompletedAt { get; set; }
}