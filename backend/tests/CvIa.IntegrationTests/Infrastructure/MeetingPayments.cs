using CvIa.Domain.Billing.Payments;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>
/// Fait se croiser des demandes de paiement au pire moment : chacune a vérifié qu'aucun paiement n'attend, aucune n'a encore écrit. Sans
/// personne à attendre au bout d'une seconde (les demandes passent l'une après l'autre), chacune continue.
/// </summary>
internal sealed class Meeting
{
    private readonly TaskCompletionSource _everyoneIsHere = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _arrived;

    /// <summary>Zéro : personne ne s'attend.</summary>
    public int Expected { get; set; }

    public async Task Wait(CancellationToken cancellationToken)
    {
        if (Expected == 0)
        {
            return;
        }

        if (Interlocked.Increment(ref _arrived) == Expected)
        {
            _everyoneIsHere.TrySetResult();
        }

        await Task.WhenAny(_everyoneIsHere.Task, Task.Delay(TimeSpan.FromSeconds(1), cancellationToken));
    }
}

/// <summary>Le vrai dépôt des paiements, avec un rendez-vous juste après la vérification « un paiement attend déjà ».</summary>
internal sealed class MeetingPayments(IPaymentRepository payments, Meeting meeting) : IPaymentRepository
{
    public Task WaitForTurn(Guid userId, CancellationToken cancellationToken) => payments.WaitForTurn(userId, cancellationToken);

    public Task<Payment?> FindByIdempotencyKey(Guid userId, string idempotencyKey, CancellationToken cancellationToken) =>
        payments.FindByIdempotencyKey(userId, idempotencyKey, cancellationToken);

    public Task<int?> CreditsOf(Guid userId, Guid paymentId, CancellationToken cancellationToken) =>
        payments.CreditsOf(userId, paymentId, cancellationToken);

    public async Task<bool> HasPendingSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken)
    {
        var pending = await payments.HasPendingSince(userId, since, cancellationToken);
        await meeting.Wait(cancellationToken);
        return pending;
    }

    public Task<Payment?> FindForSettlement(Guid paymentId, CancellationToken cancellationToken) =>
        payments.FindForSettlement(paymentId, cancellationToken);

    public Task Save(Payment payment, CancellationToken cancellationToken) => payments.Save(payment, cancellationToken);
}