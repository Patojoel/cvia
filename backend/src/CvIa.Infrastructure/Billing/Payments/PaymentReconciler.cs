using CvIa.Application.Billing.Commands.SettlePayment;
using CvIa.Application.Billing.Ports;
using CvIa.Application.Shared;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>
/// UC-023 R8, R11 : un webhook peut se perdre. Les paiements sans fin, demandés depuis plus de <c>PollAfterSeconds</c> et depuis moins de
/// <c>PollWindowHours</c>, voient leur état redemandé au fournisseur ; une réponse passe par <see cref="SettlePaymentCommand"/>, comme un webhook.
/// </summary>
internal sealed partial class PaymentReconciler(
    IServiceScopeFactory scopes,
    IPaymentProviders providers,
    IOptions<PaymentOptions> options,
    TimeProvider clock,
    ILogger<PaymentReconciler> logger)
{
    /// <summary>Un tour : rend le nombre de paiements terminés.</summary>
    public async Task<int> RunOnce(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var now = clock.GetUtcNow();
        var pending = await Unsettled(now - TimeSpan.FromHours(settings.PollWindowHours), now - TimeSpan.FromSeconds(settings.PollAfterSeconds), settings.PollBatchSize, cancellationToken);

        var settled = 0;
        foreach (var payment in pending)
        {
            var provider = providers.Find(payment.Provider);
            if (provider is null)
            {
                continue;
            }

            try
            {
                var outcome = await provider.GetOutcome(payment.PaymentId, payment.ProviderRef, cancellationToken);
                if (outcome is null)
                {
                    continue;
                }

                await using var scope = scopes.CreateAsyncScope();
                var response = await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
                    .Send(new SettlePaymentCommand(payment.PaymentId, payment.Provider, outcome, $"poll:{payment.Provider}"), cancellationToken);
                settled += response.IsSettled ? 1 : 0;
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                // Un paiement en échec ne bloque pas les autres : il sera redemandé au tour suivant.
                LogPaymentFailed(logger, payment.PaymentId, error.GetType().Name);
            }
        }

        return settled;
    }

    private async Task<List<UnsettledPayment>> Unsettled(DateTimeOffset from, DateTimeOffset until, int limit, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        // Tâche de fond, tous comptes : aucun filtre user_id, rien n'en sort vers un client.
        return await db.Database.SqlQuery<UnsettledPayment>($"""
            SELECT s.payment_id AS payment_id, c.provider AS provider, c.provider_ref AS provider_ref
            FROM payment_states s
            JOIN payment_collections c ON c.state_id = s.id
            WHERE s.requested_at > {from} AND s.requested_at <= {until}
              AND NOT EXISTS (SELECT 1 FROM payment_completed_steps d WHERE d.state_id = s.id)
            ORDER BY s.requested_at
            LIMIT {limit}
            """).ToListAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Paiements : état du paiement {PaymentId} non relu ({ErrorType})")]
    private static partial void LogPaymentFailed(ILogger logger, Guid paymentId, string errorType);

    private sealed class UnsettledPayment
    {
        public Guid PaymentId { get; set; }
        public string Provider { get; set; } = "";
        public string ProviderRef { get; set; } = "";
    }
}