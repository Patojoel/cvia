using CvIa.Domain.Billing.Payments;

namespace CvIa.UnitTests.Fakes;

/// <summary>Garde les paiements en mémoire, comme la base : un paiement se relit par son id ou par sa clé d'idempotence.</summary>
internal sealed class InMemoryPaymentRepository : IPaymentRepository
{
    private readonly Dictionary<Guid, PaymentSnapshot> _payments = [];

    public IReadOnlyCollection<PaymentSnapshot> Saved => _payments.Values;

    public int Saves { get; private set; }

    /// <summary>La référence du fournisseur ne peut pas s'écrire (base coupée).</summary>
    public bool FailsOnLaunch { get; set; }

    public void Seed(PaymentSnapshot snapshot) => _payments[snapshot.Id] = snapshot;

    public Task<Payment?> FindByIdempotencyKey(Guid userId, string idempotencyKey, CancellationToken cancellationToken) =>
        Task.FromResult(_payments.Values
            .Where(p => p.UserId == userId && p.IdempotencyKey == idempotencyKey)
            .Select(Payment.Restore)
            .SingleOrDefault());

    public Task<int?> CreditsOf(Guid userId, Guid paymentId, CancellationToken cancellationToken) =>
        Task.FromResult(_payments.TryGetValue(paymentId, out var payment) && payment.UserId == userId ? payment.Pack.Credits : (int?)null);

    /// <summary>Rien à attendre en mémoire : le vrai verrou se teste sur PostgreSQL (<c>RechargeByNotchPayTests</c>).</summary>
    public Task WaitForTurn(Guid userId, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<bool> HasPendingSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken) =>
        Task.FromResult(_payments.Values.Any(p => p.UserId == userId && p.Settlement is null && p.RequestedAt > since));

    public Task<Payment?> FindForSettlement(Guid paymentId, CancellationToken cancellationToken) =>
        Task.FromResult(_payments.TryGetValue(paymentId, out var snapshot) ? Payment.Restore(snapshot) : null);

    public Task Save(Payment payment, CancellationToken cancellationToken)
    {
        if (FailsOnLaunch && payment.IsNewlyStarted)
        {
            throw new InvalidOperationException("Base indisponible.");
        }

        Saves++;
        _payments[payment.Id] = new PaymentSnapshot(
            payment.Id, payment.StateId, payment.UserId, payment.Pack, payment.Method, payment.Provider, payment.IdempotencyKey,
            payment.ProviderRef,
            payment.RequestedAt, payment.Settlement, payment.Version + 1);
        return Task.CompletedTask;
    }
}