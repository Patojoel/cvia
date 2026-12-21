using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>
/// Le compte de crédits d'un utilisateur (clé : son <c>UserId</c>). Il porte le solde disponible, jamais négatif (UC-021 R8), et les
/// mouvements ajoutés pendant la transaction : un mouvement ne se modifie ni ne se retire (UC-020 R6).
/// </summary>
public sealed class CreditAccount : AggregateRoot
{
    /// <summary>Les crédits de bienvenue expirent 90 jours après leur attribution, dans tous les pays (UC-020 R4).</summary>
    public static readonly TimeSpan WelcomeBonusValidity = TimeSpan.FromDays(90);

    private readonly List<CreditEntry> _newEntries = [];

    private CreditAccount(Guid userId)
        : base(userId)
    {
    }

    private CreditAccount(Guid userId, int available, int version)
        : base(userId, version)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(available);
        Available = available;
    }

    public int Available { get; private set; }

    /// <summary>Les mouvements ajoutés depuis le chargement, à insérer dans le grand livre.</summary>
    public IReadOnlyList<CreditEntry> NewEntries => _newEntries;

    /// <summary>Un compte sans aucun mouvement : solde 0. Il naît avec son premier mouvement.</summary>
    public static CreditAccount Open(Guid userId) => new(userId);

    public static CreditAccount Restore(Guid userId, int available, int version) => new(userId, available, version);

    /// <summary>UC-020 : ajoute <paramref name="credits"/> crédits de bienvenue, qui expirent 90 jours plus tard (R4).</summary>
    public void GrantWelcomeBonus(Guid entryId, int credits, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(credits);
        _newEntries.Add(new CreditEntry(entryId, Id, CreditEntryKind.WelcomeBonus, credits, now, now + WelcomeBonusValidity));
        Available += credits;
    }

    /// <summary>UC-023 : ajoute les crédits d'un pack payé, sans échéance (R12), rattachés à leur paiement.</summary>
    public void Purchase(Guid entryId, int credits, Guid paymentId, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(credits);
        ArgumentOutOfRangeException.ThrowIfEqual(paymentId, Guid.Empty);
        _newEntries.Add(new CreditEntry(entryId, Id, CreditEntryKind.Purchase, credits, now, ExpiresAt: null, SourceId: paymentId));
        Available += credits;
    }
}