using System.Collections.Concurrent;

using CvIa.Application.Billing.Ports;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Garde les alertes d'argent encaissé sans crédit.</summary>
internal sealed class RecordedPaymentAlerts : IPaymentAlerts
{
    private readonly ConcurrentQueue<Guid> _paidWithoutCredit = new();

    private readonly ConcurrentQueue<Guid> _creditedLate = new();

    public IReadOnlyCollection<Guid> PaidWithoutCreditFor => _paidWithoutCredit;

    public IReadOnlyCollection<Guid> CreditedLateFor => _creditedLate;

    public void PaidWithoutCredit(Guid paymentId) => _paidWithoutCredit.Enqueue(paymentId);

    public void CreditedLate(Guid paymentId) => _creditedLate.Enqueue(paymentId);

    public void Refunded(Guid paymentId)
    {
    }

    public void AnswerForAnotherReference(Guid paymentId)
    {
    }

    public void AnswerForUnknownPayment(Guid paymentId)
    {
    }
}