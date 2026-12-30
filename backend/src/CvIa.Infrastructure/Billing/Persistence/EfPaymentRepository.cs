using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>
/// Un paiement neuf s'écrit par INSERT : l'objet, son intention « payé » et son encaissement ; son lancement s'insère ensuite, une fois (I1). Sa fin s'insère ensuite une seule fois
/// (clé <c>state_id</c>), avec la <c>version</c> lue comme jeton de concurrence : deux réponses simultanées ne terminent pas deux fois.
/// </summary>
internal sealed class EfPaymentRepository(CvIaDbContext db, OutboxWriter outbox) : IPaymentRepository
{
    public Task WaitForTurn(Guid userId, CancellationToken cancellationToken)
    {
        var turn = $"payments:{userId}";
        return db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({turn}, 0))", cancellationToken);
    }

    public async Task<Payment?> FindByIdempotencyKey(Guid userId, string idempotencyKey, CancellationToken cancellationToken)
    {
        var paymentId = await db.PaymentCollections.AsNoTracking()
            .Where(c => c.UserId == userId && c.IdempotencyKey == idempotencyKey)
            .Join(db.PaymentStates.Where(s => s.UserId == userId), c => c.StateId, s => s.Id, (c, s) => (Guid?)s.PaymentId)
            .SingleOrDefaultAsync(cancellationToken);
        return paymentId is null ? null : await Load(paymentId.Value, cancellationToken);
    }

    public Task<int?> CreditsOf(Guid userId, Guid paymentId, CancellationToken cancellationToken) =>
        db.Payments.AsNoTracking().Where(p => p.Id == paymentId && p.UserId == userId).Select(p => (int?)p.Credits).SingleOrDefaultAsync(cancellationToken);

    public Task<bool> HasPendingSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken) =>
        db.PaymentStates.AsNoTracking()
            .Where(s => s.UserId == userId && s.RequestedAt > since)
            .AnyAsync(s => !db.PaymentCompletedSteps.Any(c => c.UserId == userId && c.StateId == s.Id), cancellationToken);

    public Task<Payment?> FindForSettlement(Guid paymentId, CancellationToken cancellationToken) => Load(paymentId, cancellationToken);

    public Task Save(Payment payment, CancellationToken cancellationToken)
    {
        if (payment.IsNew)
        {
            db.Payments.Add(new PaymentRecord
            {
                Id = payment.Id,
                UserId = payment.UserId,
                PackId = payment.Pack.PackId,
                Credits = payment.Pack.Credits,
                AmountMinor = payment.Pack.AmountMinor,
                Currency = payment.Pack.Currency,
                Version = 0,
            });
            db.PaymentStates.Add(new PaymentStateRecord
            {
                Id = payment.StateId,
                UserId = payment.UserId,
                PaymentId = payment.Id,
                Step = PaymentStateRecordConfiguration.PaidStep,
                RequestedAt = payment.RequestedAt,
            });
            db.PaymentCollections.Add(new PaymentCollectionRecord
            {
                StateId = payment.StateId,
                UserId = payment.UserId,
                Provider = payment.Provider,
                Method = PaymentMethodCodes.Of(payment.Method),
                IdempotencyKey = payment.IdempotencyKey,
            });
        }

        if (payment.IsNewlyStarted && payment.ProviderRef is { } providerRef)
        {
            db.PaymentLaunches.Add(new PaymentLaunchRecord
            {
                StateId = payment.StateId,
                UserId = payment.UserId,
                Provider = payment.Provider,
                ProviderRef = providerRef,
            });
        }

        if (payment.IsNewlySettled && payment.Settlement is { } settlement)
        {
            if (!payment.IsNew)
            {
                var stub = new PaymentRecord { Id = payment.Id, UserId = payment.UserId, Version = payment.Version };
                db.Payments.Attach(stub);
                stub.Version = payment.Version + 1;
            }

            db.PaymentCompletedSteps.Add(new PaymentCompletedStepRecord
            {
                StateId = payment.StateId,
                UserId = payment.UserId,
                PaymentId = payment.Id,
                Step = PaymentStateRecordConfiguration.PaidStep,
                Outcome = settlement.Outcome == PaymentStepOutcome.Confirmed
                    ? PaymentCompletedStepRecordConfiguration.Confirmed
                    : PaymentCompletedStepRecordConfiguration.Rejected,
                CompletedBy = settlement.CompletedBy,
                CompletedAt = settlement.CompletedAt,
            });
        }

        outbox.Add(payment.PullEvents());
        return Task.CompletedTask;
    }

    private async Task<Payment?> Load(Guid paymentId, CancellationToken cancellationToken)
    {
        var payment = await db.Payments.AsNoTracking().SingleOrDefaultAsync(p => p.Id == paymentId, cancellationToken);
        if (payment is null)
        {
            return null;
        }

        var state = await db.PaymentStates.AsNoTracking()
            .SingleAsync(s => s.UserId == payment.UserId && s.PaymentId == paymentId && s.Step == PaymentStateRecordConfiguration.PaidStep, cancellationToken);
        var collection = await db.PaymentCollections.AsNoTracking()
            .SingleAsync(c => c.UserId == payment.UserId && c.StateId == state.Id, cancellationToken);
        var launch = await db.PaymentLaunches.AsNoTracking()
            .SingleOrDefaultAsync(l => l.UserId == payment.UserId && l.StateId == state.Id, cancellationToken);
        var completed = await db.PaymentCompletedSteps.AsNoTracking()
            .SingleOrDefaultAsync(c => c.UserId == payment.UserId && c.StateId == state.Id, cancellationToken);

        if (!PaymentMethodCodes.TryParse(collection.Method, out var method))
        {
            throw new InvalidOperationException("Moyen de paiement inconnu en base : ck_payment_collections_method aurait dû le refuser.");
        }

        var settlement = completed is null
            ? null
            : new PaymentSettlement(
                completed.Outcome == PaymentCompletedStepRecordConfiguration.Confirmed ? PaymentStepOutcome.Confirmed : PaymentStepOutcome.Rejected,
                completed.CompletedBy,
                completed.CompletedAt);

        return Payment.Restore(new PaymentSnapshot(
            payment.Id,
            state.Id,
            payment.UserId,
            new PaymentPack(payment.PackId, payment.Credits, payment.AmountMinor, payment.Currency),
            method,
            collection.Provider,
            collection.IdempotencyKey,
            launch?.ProviderRef,
            state.RequestedAt,
            settlement,
            payment.Version));
    }
}