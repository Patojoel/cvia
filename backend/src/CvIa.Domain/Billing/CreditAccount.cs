using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Identity.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>
/// Le compte de crédits d'un utilisateur (clé : son <c>UserId</c>). Il porte le solde disponible, jamais négatif (UC-021 R8), dont la part
/// offerte (<see cref="Offered"/>), et les mouvements ajoutés pendant la transaction : un mouvement ne se modifie ni ne se retire (UC-020 R6).
/// Les crédits offerts partent en premier (UC-024, décision du user 2026-12-21) : seul ce qui en reste peut expirer.
/// </summary>
public sealed class CreditAccount : AggregateRoot
{
    /// <summary>Les crédits offerts, de bienvenue ou de parrainage, expirent 90 jours après leur attribution, dans tous les pays (UC-020 R4).</summary>
    public static readonly TimeSpan WelcomeBonusValidity = TimeSpan.FromDays(90);

    private readonly List<CreditEntry> _newEntries = [];
    private readonly List<CreditReservation> _newReservations = [];
    private readonly List<CreditReservation> _completedReservations = [];

    private readonly List<CreditAdjustment> _newAdjustments = [];

    private CreditAccount(Guid userId)
        : base(userId)
    {
    }

    private CreditAccount(Guid userId, int available, int offered, int version)
        : base(userId, version)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offered);
        ArgumentOutOfRangeException.ThrowIfLessThan(available, offered);
        Available = available;
        Offered = offered;
    }

    public int Available { get; private set; }

    /// <summary>La part du solde qui vient de crédits offerts, consommée en premier.</summary>
    public int Offered { get; private set; }

    /// <summary>Les mouvements ajoutés depuis le chargement, à insérer dans le grand livre.</summary>
    public IReadOnlyList<CreditEntry> NewEntries => _newEntries;

    /// <summary>Les réservations ouvertes pendant ce chargement, à insérer.</summary>
    public IReadOnlyList<CreditReservation> NewReservations => _newReservations;

    /// <summary>Les réservations terminées pendant ce chargement : leur fin est à insérer.</summary>
    public IReadOnlyList<CreditReservation> CompletedReservations => _completedReservations;

    /// <summary>Les corrections faites pendant ce chargement : leur détail est à insérer.</summary>
    public IReadOnlyList<CreditAdjustment> NewAdjustments => _newAdjustments;

    /// <summary>Un compte sans aucun mouvement : solde 0. Il naît avec son premier mouvement.</summary>
    public static CreditAccount Open(Guid userId) => new(userId);

    public static CreditAccount Restore(Guid userId, int available, int version, int offered = 0) => new(userId, available, offered, version);

    /// <summary>UC-020 : ajoute <paramref name="credits"/> crédits de bienvenue, offerts, qui expirent 90 jours plus tard (R4).</summary>
    public void GrantWelcomeBonus(Guid entryId, int credits, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(credits);
        _newEntries.Add(new CreditEntry(entryId, Id, CreditEntryKind.WelcomeBonus, credits, now, now + WelcomeBonusValidity));
        Available += credits;
        Offered += credits;
    }

    /// <summary>
    /// UC-106 : ajoute <paramref name="credits"/> crédits de parrainage, offerts, qui expirent comme ceux de bienvenue (PRD R10).
    /// <paramref name="sourceId"/> : ce qui les a causés, une seule fois par cause.
    /// </summary>
    public void GrantReferralBonus(Guid entryId, int credits, Guid sourceId, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(credits);
        ArgumentOutOfRangeException.ThrowIfEqual(sourceId, Guid.Empty);
        _newEntries.Add(new CreditEntry(entryId, Id, CreditEntryKind.ReferralBonus, credits, now, now + WelcomeBonusValidity, sourceId));
        Available += credits;
        Offered += credits;
    }

    /// <summary>UC-023 : ajoute les crédits d'un pack payé, sans échéance (R12), rattachés à leur paiement.</summary>
    public void Purchase(Guid entryId, int credits, Guid paymentId, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(credits);
        ArgumentOutOfRangeException.ThrowIfEqual(paymentId, Guid.Empty);
        _newEntries.Add(new CreditEntry(entryId, Id, CreditEntryKind.Purchase, credits, now, ExpiresAt: null, SourceId: paymentId));
        Available += credits;
    }

    public const int MaxAdjustment = 100;

    /// <summary>UC-076 R10 : les crédits qu'un admin peut ajouter en 24 heures, tous comptes réunis.</summary>
    public const int MaxAddedPerDay = 500;

    /// <summary>
    /// UC-076 : la correction d'un solde par un admin, toujours une nouvelle ligne au grand livre (R1). <paramref name="source"/> : le paiement ou
    /// la tâche qu'elle répare (R9), exigé pour ces deux motifs seulement.
    /// </summary>
    public void Adjust(
        Guid entryId,
        int amount,
        CreditAdjustmentReason reason,
        string comment,
        Guid adminId,
        string idempotencyKey,
        CreditAdjustmentSource? source,
        bool accountBeingDeleted,
        DateTimeOffset now)
    {
        if (adminId == Id)
        {
            throw new CreditAdjustmentOwnAccount();
        }

        if (accountBeingDeleted)
        {
            throw new AccountDeletionPending();
        }

        if (amount is 0 or < -MaxAdjustment or > MaxAdjustment)
        {
            throw new CreditAdjustmentOutOfRange();
        }

        if (reason is CreditAdjustmentReason.TaskRefund or CreditAdjustmentReason.UncreditedPayment
            ? source is null || amount < 0 || amount > source.Credits
            : source is not null)
        {
            throw new CreditAdjustmentSourceInvalid();
        }

        if (CreditAdjustmentComment.LooksPersonal(comment))
        {
            throw new CreditAdjustmentCommentPersonalData();
        }

        // Les crédits réservés par une tâche ont déjà quitté le disponible (R3).
        if (Available + amount < 0)
        {
            throw new InsufficientCredits();
        }

        DateTimeOffset? expiresAt = null;
        if (amount > 0 && reason == CreditAdjustmentReason.CommercialGesture)
        {
            expiresAt = now + WelcomeBonusValidity;
            Offered += amount;
        }
        else if (amount < 0)
        {
            // Les crédits achetés partent d'abord ; les offerts, seulement au-delà (ils expirent d'eux-mêmes).
            Offered -= Math.Max(0, -amount - (Available - Offered));
        }

        var before = Available;
        Available += amount;
        _newEntries.Add(new CreditEntry(entryId, Id, CreditEntryKind.Adjustment, amount, now, expiresAt, source?.Id));
        _newAdjustments.Add(new CreditAdjustment(entryId, Id, adminId, reason, amount, idempotencyKey));
        Record(new CreditsAdjusted(Id, adminId, amount, reason, before, Available, comment, now));
    }

    /// <summary>
    /// UC-024 : le lot de crédits offerts <paramref name="lot"/> arrive à échéance. Les lots offerts partent dans l'ordre de leur échéance :
    /// ce qui reste de celui-ci est la part offerte du solde au-delà des lots suivants encore valides (<paramref name="laterLotsCredits"/>).
    /// Ce reste expire ; le mouvement s'écrit même à 0, pour marquer le lot traité (R3). Rend le nombre de crédits expirés.
    /// </summary>
    public int ExpireWelcomeBonus(Guid entryId, CreditEntry lot, int laterLotsCredits, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lot);
        ArgumentOutOfRangeException.ThrowIfNegative(laterLotsCredits);
        if (lot.UserId != Id || lot.Amount <= 0 || lot.ExpiresAt is not { } dueAt || now < dueAt)
        {
            throw new InvalidOperationException("Seul un lot de crédits offerts de ce compte, arrivé à échéance, peut expirer.");
        }

        var expired = Math.Clamp(Offered - laterLotsCredits, 0, lot.Amount);
        _newEntries.Add(new CreditEntry(entryId, Id, CreditEntryKind.Expiry, -expired, now, ExpiresAt: null, SourceId: lot.Id));
        Available -= expired;
        Offered -= expired;
        return expired;
    }

    /// <summary>
    /// UC-025 : met de côté <paramref name="credits"/> crédits pour la tâche <paramref name="sourceId"/>. Ils quittent le solde tout de suite,
    /// offerts d'abord (R1). Solde trop bas : <see cref="InsufficientCredits"/>, rien n'est pris (R2).
    /// </summary>
    public CreditReservation Reserve(Guid reservationId, Guid entryId, Guid sourceId, int credits, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(credits);
        ArgumentOutOfRangeException.ThrowIfEqual(sourceId, Guid.Empty);
        if (Available < credits)
        {
            throw new InsufficientCredits();
        }

        var fromOffered = Math.Min(Offered, credits);
        var reservation = new CreditReservation(reservationId, Id, sourceId, credits, fromOffered, now, Completion: null);
        _newReservations.Add(reservation);
        _newEntries.Add(new CreditEntry(entryId, Id, CreditEntryKind.Debit, -credits, now, ExpiresAt: null, SourceId: reservationId));
        Available -= credits;
        Offered -= fromOffered;
        return reservation;
    }

    /// <summary>
    /// UC-121 R5 : réserve et débite en une seule opération, pour ce qui est donné tout de suite. Solde trop bas :
    /// <see cref="InsufficientCredits"/>, rien n'est pris.
    /// </summary>
    public CreditReservation Spend(Guid reservationId, Guid entryId, Guid sourceId, int credits, DateTimeOffset now)
    {
        var reservation = Reserve(reservationId, entryId, sourceId, credits, now);
        Complete(reservation, CreditReservationOutcome.Debited, now);
        return _completedReservations[^1];
    }

    /// <summary>UC-025 R3 : la tâche a réussi, la réservation devient un débit définitif. Déjà débitée : rien, et <c>false</c> (R6).</summary>
    public bool Debit(CreditReservation reservation, DateTimeOffset now) =>
        Complete(reservation, CreditReservationOutcome.Debited, now);

    /// <summary>
    /// UC-112 R2 : la tâche a réussi pour moins que prévu. <paramref name="price"/> crédits sont débités, offerts d'abord comme à la
    /// réservation ; le reste revient, avec les règles d'un remboursement. Déjà débitée : rien, et <c>false</c>.
    /// </summary>
    public bool Debit(
        CreditReservation reservation, int price, Guid refundEntryId, Guid expiryEntryId, int offeredCapacity, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(reservation);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(price, reservation.Credits);
        ArgumentOutOfRangeException.ThrowIfNegative(offeredCapacity);
        if (!Complete(reservation, CreditReservationOutcome.Debited, now))
        {
            return false;
        }

        if (price < reservation.Credits)
        {
            GiveBack(
                reservation.Id, reservation.Credits - price, Math.Max(0, reservation.OfferedCredits - price),
                refundEntryId, expiryEntryId, offeredCapacity, now);
        }

        return true;
    }

    /// <summary>
    /// UC-025 R4, R5 : la tâche a échoué, les crédits reviennent. La part offerte redevient offerte dans la limite de
    /// <paramref name="offeredCapacity"/> (les crédits des lots offerts encore valides) ; au-delà, son lot a expiré entre-temps : elle expire.
    /// Déjà rendue : rien, et <c>false</c> (R6).
    /// </summary>
    public bool Refund(CreditReservation reservation, Guid refundEntryId, Guid expiryEntryId, int offeredCapacity, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offeredCapacity);
        if (!Complete(reservation, CreditReservationOutcome.Refunded, now))
        {
            return false;
        }

        GiveBack(reservation.Id, reservation.Credits, reservation.OfferedCredits, refundEntryId, expiryEntryId, offeredCapacity, now);
        return true;
    }

    private void GiveBack(
        Guid reservationId, int credits, int offered, Guid refundEntryId, Guid expiryEntryId, int offeredCapacity, DateTimeOffset now)
    {
        _newEntries.Add(new CreditEntry(refundEntryId, Id, CreditEntryKind.Refund, credits, now, ExpiresAt: null, SourceId: reservationId));
        Available += credits;

        var stillOffered = Math.Min(offered, Math.Max(0, offeredCapacity - Offered));
        Offered += stillOffered;
        var lapsed = offered - stillOffered;
        if (lapsed > 0)
        {
            _newEntries.Add(new CreditEntry(expiryEntryId, Id, CreditEntryKind.Expiry, -lapsed, now, ExpiresAt: null, SourceId: reservationId));
            Available -= lapsed;
        }
    }

    private bool Complete(CreditReservation reservation, CreditReservationOutcome outcome, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(reservation);
        if (reservation.UserId != Id)
        {
            throw new InvalidOperationException("Cette réservation appartient à un autre compte.");
        }

        if (reservation.Completion is { } done)
        {
            return done.Outcome == outcome ? false : throw new CreditReservationAlreadyCompleted();
        }

        _completedReservations.Add(reservation with { Completion = new CreditReservationCompletion(outcome, now) });
        return true;
    }
}