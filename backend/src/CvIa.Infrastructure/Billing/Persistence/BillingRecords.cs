namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>Une ligne du grand livre : insérée, jamais modifiée (UC-020 R6).</summary>
internal sealed class CreditEntryRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Kind { get; set; } = "";
    public int Amount { get; set; }
    public Guid? SourceId { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Le solde en cache, écrit dans la transaction de chaque mouvement ; jamais négatif (UC-021 R8). <c>offered</c> : sa part offerte (UC-024).</summary>
internal sealed class CreditBalanceRecord
{
    public Guid UserId { get; set; }
    public int Available { get; set; }
    public int Offered { get; set; }
    public int Version { get; set; }
}

/// <summary>UC-025 : l'intention « réserver des crédits pour une tâche », insérée une fois.</summary>
internal sealed class CreditReservationRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    /// <summary>La tâche qui consomme (ex. une tâche IA) : une réservation par tâche.</summary>
    public Guid SourceId { get; set; }

    public int Credits { get; set; }
    public int OfferedCredits { get; set; }
    public DateTimeOffset ReservedAt { get; set; }
}

/// <summary>UC-025 : la fin d'une réservation, débitée ou rendue, insérée une fois.</summary>
internal sealed class CreditReservationCompletedStepRecord
{
    public Guid ReservationId { get; set; }
    public Guid UserId { get; set; }
    public string Outcome { get; set; } = "";
    public DateTimeOffset CompletedAt { get; set; }
}

/// <summary>Une empreinte de numéro déjà créditée (UC-020 R1). Sans <c>user_id</c> : elle survit à la suppression du compte.</summary>
internal sealed class WelcomeBonusGrantRecord
{
    public byte[] PhoneNumberFingerprint { get; set; } = [];
    public DateTimeOffset GrantedAt { get; set; }
}

/// <summary>Les réglages de <c>Billing</c> par pays : crédits de bienvenue (UC-020 R3) et devise des packs (UC-022).</summary>
internal sealed class BillingCountryRecord
{
    public string CountryCode { get; set; } = "";
    public int WelcomeBonusCredits { get; set; }

    /// <summary>Code ISO 4217 (ex. XAF).</summary>
    public string Currency { get; set; } = "";
}

/// <summary>Un pack de crédits d'un pays (UC-022). Donnée de référence, sans <c>user_id</c>.</summary>
internal sealed class CreditPackRecord
{
    public Guid Id { get; set; }
    public string CountryCode { get; set; } = "";
    public string Code { get; set; } = "";
    public int Credits { get; set; }

    /// <summary>Prix dans la plus petite unité de la devise du pays.</summary>
    public long PriceMinor { get; set; }

    public short Position { get; set; }
    public bool IsFeatured { get; set; }
}