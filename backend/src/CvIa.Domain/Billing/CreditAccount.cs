using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing;

/// <summary>
/// Le compte de crédits d'un utilisateur (clé : son <c>UserId</c>). Il porte le solde disponible, jamais négatif (UC-021 R8), dont la part
/// offerte (<see cref="Offered"/>), et les mouvements ajoutés pendant la transaction : un mouvement ne se modifie ni ne se retire (UC-020 R6).
/// Les crédits offerts partent en premier (UC-024, décision du user 2026-12-21) : seul ce qui en reste peut expirer.
/// </summary>
public sealed class CreditAccount : AggregateRoot
{
    /// <summary>Les crédits de bienvenue expirent 90 jours après leur attribution, dans tous les pays (UC-020 R4).</summary>
    public static readonly TimeSpan WelcomeBonusValidity = TimeSpan.FromDays(90);

    private readonly List<CreditEntry> _newEntries = [];
    private readonly List<CreditReservation> _newReservations = [];
    private readonly List<CreditReservation> _completedReservations = [];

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

    /// <summary>UC-023 : ajoute les crédits d'un pack payé, sans échéance (R12), rattachés à leur paiement.</summary>
    public void Purchase(Guid entryId, int credits, Guid paymentId, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(credits);
        ArgumentOutOfRangeException.ThrowIfEqual(paymentId, Guid.Empty);
        _newEntries.Add(new CreditEntry(entryId, Id, CreditEntryKind.Purchase, credits, now, ExpiresAt: null, SourceId: paymentId));
        Available += credits;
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
        if (lot.Kind != CreditEntryKind.WelcomeBonus || lot.UserId != Id || lot.ExpiresAt is not { } dueAt || now < dueAt)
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

    /// <summary>UC-025 R3 : la tâche a réussi, la réservation devient un débit définitif. Déjà débitée : rien, et <c>false</c> (R6).</summary>
    public bool Debit(CreditReservation reservation, DateTimeOffset now) =>
        Complete(reservation, CreditReservationOutcome.Debited, now);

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

        _newEntries.Add(new CreditEntry(refundEntryId, Id, CreditEntryKind.Refund, reservation.Credits, now, ExpiresAt: null, SourceId: reservation.Id));
        Available += reservation.Credits;

        var stillOffered = Math.Min(reservation.OfferedCredits, Math.Max(0, offeredCapacity - Offered));
        Offered += stillOffered;
        var lapsed = reservation.OfferedCredits - stillOffered;
        if (lapsed > 0)
        {
            _newEntries.Add(new CreditEntry(expiryEntryId, Id, CreditEntryKind.Expiry, -lapsed, now, ExpiresAt: null, SourceId: reservation.Id));
            Available -= lapsed;
        }

        return true;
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