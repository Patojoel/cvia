using System.Collections.Concurrent;

using CvIa.Application.Billing.Ports;

using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>Les alertes de paiement vont au journal, une fois par paiement : la relance retrouve la même à chaque tour.</summary>
internal sealed partial class LogPaymentAlerts(ILogger<LogPaymentAlerts> logger) : IPaymentAlerts
{
    private const int MaxRemembered = 10_000;

    private readonly ConcurrentDictionary<(string Alert, Guid PaymentId), bool> _written = new();

    public void PaidWithoutCredit(Guid paymentId) => Once(nameof(PaidWithoutCredit), paymentId, LogPaidWithoutCredit);

    public void CreditedLate(Guid paymentId) => Once(nameof(CreditedLate), paymentId, LogCreditedLate);

    public void Refunded(Guid paymentId) => Once(nameof(Refunded), paymentId, LogRefunded);

    public void AnswerForAnotherReference(Guid paymentId) => Once(nameof(AnswerForAnotherReference), paymentId, LogAnotherReference);

    public void AnswerForUnknownPayment(Guid paymentId) => Once(nameof(AnswerForUnknownPayment), paymentId, LogUnknownPayment);

    private void Once(string alert, Guid paymentId, Action<ILogger, Guid> write)
    {
        // Mémoire bornée : mieux vaut répéter une alerte que grossir sans fin.
        if (_written.Count >= MaxRemembered)
        {
            _written.Clear();
        }

        if (_written.TryAdd((alert, paymentId), true))
        {
            write(logger, paymentId);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Paiements : encaissé sans crédit, paiement {PaymentId} (à corriger, UC-076)")]
    private static partial void LogPaidWithoutCredit(ILogger logger, Guid paymentId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Paiements : crédits du paiement {PaymentId} ajoutés en retard par la relance, l'événement de confirmation s'est perdu")]
    private static partial void LogCreditedLate(ILogger logger, Guid paymentId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Paiements : remboursé chez le fournisseur, crédits non repris, paiement {PaymentId} (à vérifier, UC-076)")]
    private static partial void LogRefunded(ILogger logger, Guid paymentId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Paiements : réponse sur une autre référence ignorée, paiement {PaymentId}")]
    private static partial void LogAnotherReference(ILogger logger, Guid paymentId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Paiements : message signé pour un paiement inconnu {PaymentId}")]
    private static partial void LogUnknownPayment(ILogger logger, Guid paymentId);
}