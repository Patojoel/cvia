using CvIa.Application.Billing.Ports;

namespace CvIa.UnitTests.Fakes;

/// <summary>Garde les alertes de paiement levées.</summary>
internal sealed class RecordingPaymentAlerts : IPaymentAlerts
{
    public List<string> Raised { get; } = [];

    public void PaidWithoutCredit(Guid paymentId) => Raised.Add($"paid-without-credit:{paymentId}");

    public void CreditedLate(Guid paymentId) => Raised.Add($"credited-late:{paymentId}");

    public void Refunded(Guid paymentId) => Raised.Add($"refunded:{paymentId}");

    public void AnswerForAnotherReference(Guid paymentId) => Raised.Add($"another-reference:{paymentId}");

    public void AnswerForUnknownPayment(Guid paymentId) => Raised.Add($"unknown-payment:{paymentId}");
}