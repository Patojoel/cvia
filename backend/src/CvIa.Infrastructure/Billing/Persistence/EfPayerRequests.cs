using System.Security.Cryptography;
using System.Text;

using CvIa.Application.Billing.Commands.StartPayment;
using CvIa.Domain.Billing.Payments;
using CvIa.Infrastructure.Identity.Options;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>
/// UC-023 R15 : seule une empreinte à clé secrète du numéro est écrite, préfixée <c>payer|</c> pour ne pas se rapprocher des empreintes de la
/// connexion. <c>PaymentReconciler</c> efface les lignes de plus d'une heure.
/// </summary>
internal sealed class EfPayerRequests(CvIaDbContext db, IOptions<IdentitySecretsOptions> secrets) : IPayerRequests
{
    public async Task<IReadOnlyCollection<DateTimeOffset>> LockAndLoad(PayerPhoneNumber payer, DateTimeOffset since, CancellationToken cancellationToken)
    {
        var fingerprint = Fingerprint(payer);
        var turn = $"payer:{Convert.ToHexStringLower(fingerprint)}";
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({turn}, 0))", cancellationToken);

        // Tous comptes confondus, c'est la règle : aucun filtre user_id, et seules des dates sortent.
        // Par payment_states : payment_completed_steps n'a pas d'index sur payment_id.
        return await db.Database.SqlQuery<DateTimeOffset>($"""
            SELECT r.requested_at AS "Value"
            FROM payer_requests r
            WHERE r.payer_fingerprint = {fingerprint} AND r.requested_at > {since}
              AND NOT EXISTS (
                  SELECT 1 FROM payment_states s
                  JOIN payment_completed_steps d ON d.state_id = s.id
                  WHERE s.payment_id = r.payment_id AND d.completed_by = {StartPaymentHandler.LaunchUnavailable})
            """).ToListAsync(cancellationToken);
    }

    public Task Add(PayerPhoneNumber payer, Payment payment, CancellationToken cancellationToken)
    {
        db.PayerRequests.Add(new PayerRequestRecord
        {
            PaymentId = payment.Id,
            UserId = payment.UserId,
            PayerFingerprint = Fingerprint(payer),
            RequestedAt = payment.RequestedAt,
        });
        return Task.CompletedTask;
    }

    private byte[] Fingerprint(PayerPhoneNumber payer)
    {
        var key = secrets.Value.DecodeHashingKey() ?? throw new InvalidOperationException("Identity:Secrets:HashingKey invalide.");
        return HMACSHA256.HashData(key, Encoding.UTF8.GetBytes("payer|" + payer.E164));
    }
}