using CvIa.Domain.Shared;

namespace CvIa.Domain.Billing.Payments;

/// <summary>
/// UC-023 : l'achat d'un pack. Il fige le pack à sa création (R3), attend la réponse du fournisseur, et ne se termine qu'une fois (R10).
/// Seule une confirmation du montant figé annonce les crédits (R8, R9).
/// </summary>
public sealed class Payment : AggregateRoot
{
    /// <summary>Sans réponse au bout de ce délai, le paiement est « expiré » pour le candidat ; une confirmation tardive compte encore (R11).</summary>
    public static readonly TimeSpan PendingFor = TimeSpan.FromMinutes(10);

    private Payment(Guid id, Guid stateId, Guid userId, PaymentPack pack, PaymentMethod method, string provider, string idempotencyKey, DateTimeOffset requestedAt)
        : base(id)
    {
        StateId = stateId;
        UserId = userId;
        Pack = pack;
        Method = method;
        Provider = provider;
        IdempotencyKey = idempotencyKey;
        RequestedAt = requestedAt;
    }

    private Payment(PaymentSnapshot snapshot)
        : base(snapshot.Id, snapshot.Version)
    {
        StateId = snapshot.StateId;
        UserId = snapshot.UserId;
        Pack = snapshot.Pack;
        Method = snapshot.Method;
        Provider = snapshot.Provider;
        IdempotencyKey = snapshot.IdempotencyKey;
        ProviderRef = snapshot.ProviderRef;
        RequestedAt = snapshot.RequestedAt;
        Settlement = snapshot.Settlement;
    }

    /// <summary>L'intention « payé » : une par paiement.</summary>
    public Guid StateId { get; }

    public Guid UserId { get; }

    public PaymentPack Pack { get; }

    public PaymentMethod Method { get; }

    /// <summary>Le fournisseur choisi par le réglage du pays (ex. <c>simulator</c>).</summary>
    public string Provider { get; }

    public string IdempotencyKey { get; }

    /// <summary>La référence rendue par le fournisseur au lancement ; <c>null</c> tant que l'encaissement n'est pas lancé (I1).</summary>
    public string? ProviderRef { get; private set; }

    public DateTimeOffset RequestedAt { get; }

    public PaymentSettlement? Settlement { get; private set; }

    /// <summary>Vrai si la fin vient d'être écrite pendant ce chargement : le repository l'insère.</summary>
    public bool IsNewlySettled { get; private set; }

    /// <summary>Vrai si le lancement vient d'être noté pendant ce chargement : le repository l'insère.</summary>
    public bool IsNewlyStarted { get; private set; }

    public static Payment Request(
        Guid paymentId,
        Guid stateId,
        Guid userId,
        PaymentPack pack,
        PaymentMethod method,
        string provider,
        string idempotencyKey,
        DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(stateId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(pack);
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        return new Payment(paymentId, stateId, userId, pack, method, provider, idempotencyKey, now);
    }

    public static Payment Restore(PaymentSnapshot snapshot) => new(snapshot);

    /// <summary>
    /// Note la référence du fournisseur, une fois l'encaissement lancé. Le paiement est enregistré avant (I1) : un encaissement ne part
    /// jamais pour un paiement que nous ne connaîtrions pas.
    /// </summary>
    public void Started(string providerRef)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerRef);
        if (ProviderRef is not null)
        {
            throw new InvalidOperationException("L'encaissement de ce paiement est déjà lancé.");
        }

        ProviderRef = providerRef;
        IsNewlyStarted = true;
    }

    /// <summary>
    /// Une réponse de fournisseur ne concerne ce paiement que si elle nomme la référence enregistrée : avant son enregistrement, aucune
    /// ne le termine. <c>null</c> : la fin vient de nous.
    /// </summary>
    public bool Concerns(string? providerRef) => providerRef is null || ProviderRef == providerRef;

    /// <summary>Le fournisseur dit avoir encaissé, et ce paiement est refusé : de l'argent est pris sans crédit.</summary>
    public bool IsPaidWithoutCredit(PaymentOutcome outcome) => outcome.IsConfirmed && Settlement?.Outcome == PaymentStepOutcome.Rejected;

    /// <summary>En attente : aucune fin, et moins de 10 minutes depuis la demande (R11).</summary>
    public bool IsPendingAt(DateTimeOffset now) => Settlement is null && now < RequestedAt + PendingFor;

    /// <summary>
    /// Termine le paiement avec la réponse du fournisseur. Déjà terminé : rien, et <c>false</c> (R10). Confirmé d'un autre montant
    /// ou d'une autre devise : refusé (R9). Confirmé du montant figé : <see cref="PaymentConfirmed"/>.
    /// </summary>
    public bool Settle(PaymentOutcome outcome, string completedBy, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        ArgumentException.ThrowIfNullOrWhiteSpace(completedBy);
        if (Settlement is not null)
        {
            return false;
        }

        var paid = outcome.IsConfirmed && outcome.AmountMinor == Pack.AmountMinor && outcome.Currency == Pack.Currency;
        Settlement = new PaymentSettlement(paid ? PaymentStepOutcome.Confirmed : PaymentStepOutcome.Rejected, completedBy, now);
        IsNewlySettled = true;
        if (paid)
        {
            Record(new PaymentConfirmed(Id, UserId, Pack.Credits, now));
        }

        return true;
    }
}