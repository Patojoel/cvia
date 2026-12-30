using CvIa.Application.Billing.Commands.PurchaseCredits;
using CvIa.Application.Billing.Commands.SettlePayment;
using CvIa.Application.Billing.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;
using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>
/// UC-023 R8, R11 : un webhook peut se perdre. Les paiements sans fin, demandés depuis plus de <c>PollAfterSeconds</c> et depuis moins de
/// <c>PollWindowHours</c>, voient leur état redemandé au fournisseur ; une réponse passe par <see cref="SettlePaymentCommand"/>, comme un webhook.
/// Les paiements refusés sont relus aussi, plus rarement : si l'opérateur a encaissé quand même, l'alerte part sans webhook. Au même rythme,
/// un paiement confirmé qui n'a toujours pas ses crédits les reçoit : son événement a épuisé ses essais, personne d'autre ne le reprendrait.
/// </summary>
internal sealed partial class PaymentReconciler(
    IServiceScopeFactory scopes,
    IPaymentProviders providers,
    IPaymentAlerts alerts,
    IOptions<PaymentOptions> options,
    TimeProvider clock,
    ILogger<PaymentReconciler> logger)
{
    /// <summary>L'événement de confirmation a ses propres essais, sur environ 14 minutes : la relance ne passe qu'après eux.</summary>
    private static readonly TimeSpan CreditsDelay = TimeSpan.FromMinutes(15);

    /// <summary>Assez long pour couvrir une panne de plusieurs jours.</summary>
    private static readonly TimeSpan CreditsWindow = TimeSpan.FromDays(30);

    private DateTimeOffset _refusedReadAt = DateTimeOffset.MinValue;

    /// <summary>Un tour : rend le nombre de paiements terminés.</summary>
    public async Task<int> RunOnce(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var now = clock.GetUtcNow();
        var from = now - TimeSpan.FromHours(settings.PollWindowHours);
        var readsRefused = now - _refusedReadAt >= TimeSpan.FromMinutes(settings.RefusedPollIntervalMinutes);
        var payments = await Unsettled(from, now - TimeSpan.FromSeconds(settings.PollAfterSeconds), settings.PollBatchSize, cancellationToken);
        if (readsRefused)
        {
            _refusedReadAt = now;
            payments.AddRange(await Refused(from, settings.PollBatchSize, cancellationToken));
            await GiveMissingCredits(now, settings.PollBatchSize, cancellationToken);
        }

        var settled = 0;
        foreach (var payment in payments)
        {
            var provider = providers.Find(payment.Provider);
            if (provider is null)
            {
                continue;
            }

            try
            {
                var outcome = await provider.GetOutcome(payment.PaymentId, payment.ProviderRef, cancellationToken);
                if (outcome is null || (payment.IsRefused && !outcome.IsConfirmed))
                {
                    continue;
                }

                await using var scope = scopes.CreateAsyncScope();
                var response = await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
                    .Send(new SettlePaymentCommand(payment.PaymentId, payment.Provider, payment.ProviderRef, outcome, $"poll:{payment.Provider}"), cancellationToken);
                settled += response.IsSettled ? 1 : 0;
            }
            // Un délai dépassé d'un client HTTP est aussi une annulation : seul l'arrêt demandé par l'appelant sort du tour.
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                // Un paiement en échec ne bloque pas les autres : il sera redemandé au tour suivant.
                LogPaymentFailed(logger, payment.PaymentId, error.GetType().Name);
            }
        }

        // En dernier : si l'effacement échoue, les paiements ont quand même été relus.
        if (readsRefused)
        {
            await ForgetPayers(now - PayerRequestLimit.Window, cancellationToken);
        }

        return settled;
    }

    /// <summary>UC-023 R15 : l'empreinte d'un numéro payeur ne sert plus passé une heure.</summary>
    private async Task ForgetPayers(DateTimeOffset until, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        await db.PayerRequests.Where(r => r.RequestedAt <= until).ExecuteDeleteAsync(cancellationToken);
    }

    private async Task GiveMissingCredits(DateTimeOffset now, int limit, CancellationToken cancellationToken)
    {
        foreach (var payment in await Uncredited(now - CreditsWindow, now - CreditsDelay, limit, cancellationToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var purchase = await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
                    .Send(new PurchaseCreditsCommand(payment.UserId, payment.PaymentId, payment.Credits), cancellationToken);
                if (purchase.Credits > 0)
                {
                    alerts.CreditedLate(payment.PaymentId);
                }
            }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                LogPaymentFailed(logger, payment.PaymentId, error.GetType().Name);
                // Une course perdue se rejoue au tour suivant : l'annoncer ferait ajouter les crédits à la main, en trop.
                if (error is not ConflictError)
                {
                    alerts.PaidWithoutCredit(payment.PaymentId);
                }
            }
        }
    }

    private async Task<List<PaymentToCredit>> Uncredited(DateTimeOffset from, DateTimeOffset until, int limit, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        // Tâche de fond, tous comptes : aucun filtre user_id. Une correction du support compte comme réglée (UC-076 R9).
        return await db.Database.SqlQuery<PaymentToCredit>($"""
            SELECT p.id AS payment_id, p.user_id AS user_id, p.credits AS credits
            FROM payment_completed_steps d
            JOIN payments p ON p.id = d.payment_id
            WHERE d.outcome = 'confirmed' AND d.completed_at > {from} AND d.completed_at <= {until}
              AND NOT EXISTS (SELECT 1 FROM credit_entries e WHERE e.source_id = p.id AND e.kind IN ('purchase', 'adjustment'))
            ORDER BY random()
            LIMIT {limit}
            """).ToListAsync(cancellationToken);
    }

    private async Task<List<PaymentToRead>> Unsettled(DateTimeOffset from, DateTimeOffset until, int limit, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        // Tâche de fond, tous comptes : aucun filtre user_id, rien n'en sort vers un client.
        // Au hasard : triés par âge, des paiements qui restent sans réponse occuperaient le lot et les suivants ne seraient jamais relus.
        return await db.Database.SqlQuery<PaymentToRead>($"""
            SELECT s.payment_id AS payment_id, l.provider AS provider, l.provider_ref AS provider_ref, false AS is_refused
            FROM payment_states s
            JOIN payment_launches l ON l.state_id = s.id
            WHERE s.requested_at > {from} AND s.requested_at <= {until}
              AND NOT EXISTS (SELECT 1 FROM payment_completed_steps d WHERE d.state_id = s.id)
            ORDER BY random()
            LIMIT {limit}
            """).ToListAsync(cancellationToken);
    }

    private async Task<List<PaymentToRead>> Refused(DateTimeOffset from, int limit, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        // Tâche de fond, tous comptes : aucun filtre user_id. Au hasard, comme ci-dessus.
        return await db.Database.SqlQuery<PaymentToRead>($"""
            SELECT s.payment_id AS payment_id, l.provider AS provider, l.provider_ref AS provider_ref, true AS is_refused
            FROM payment_states s
            JOIN payment_launches l ON l.state_id = s.id
            JOIN payment_completed_steps d ON d.state_id = s.id
            WHERE s.requested_at > {from} AND d.outcome = 'rejected'
            ORDER BY random()
            LIMIT {limit}
            """).ToListAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Paiements : état du paiement {PaymentId} non relu ({ErrorType})")]
    private static partial void LogPaymentFailed(ILogger logger, Guid paymentId, string errorType);

    private sealed class PaymentToCredit
    {
        public Guid PaymentId { get; set; }
        public Guid UserId { get; set; }
        public int Credits { get; set; }
    }

    private sealed class PaymentToRead
    {
        public Guid PaymentId { get; set; }
        public string Provider { get; set; } = "";
        public string ProviderRef { get; set; } = "";
        public bool IsRefused { get; set; }
    }
}