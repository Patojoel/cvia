namespace CvIa.Application.Billing.Ports;

/// <summary>Ce qu'une réponse de fournisseur laisse à voir par un humain. Seul notre id de paiement sort : jamais de numéro.</summary>
public interface IPaymentAlerts
{
    /// <summary>De l'argent a été encaissé sans crédit, même pour une référence ou un paiement inconnus : le support corrige (UC-076).</summary>
    void PaidWithoutCredit(Guid paymentId);

    /// <summary>Un paiement confirmé attendait encore ses crédits : la relance vient de les ajouter. Rien à corriger, mais une panne à comprendre.</summary>
    void CreditedLate(Guid paymentId);

    /// <summary>Le fournisseur a remboursé ce paiement. Les crédits ne sont pas repris d'office : le support décide (UC-076).</summary>
    void Refunded(Guid paymentId);

    /// <summary>Un refus parle d'une autre référence que celle enregistrée pour ce paiement : elle est ignorée.</summary>
    void AnswerForAnotherReference(Guid paymentId);

    /// <summary>Un refus signé vise un paiement que nous ne connaissons pas.</summary>
    void AnswerForUnknownPayment(Guid paymentId);
}