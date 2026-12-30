namespace CvIa.Domain.Identity;

/// <summary>UC-111 R4 : prévient qu'un pays a épuisé son budget d'envoi.</summary>
public interface IOtpBudgetAlerts
{
    void BudgetHalfUsed(string countryCode);

    void BudgetReached(string countryCode);

    /// <summary>Une demande ordinaire est refusée alors que le budget n'est pas plein : la réserve est seule disponible.</summary>
    void OrdinaryRequestsRefused(string countryCode);
}