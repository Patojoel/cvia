namespace CvIa.Domain.Billing;

/// <summary>Donnée de référence par pays, en base (UC-020 R3) : aucun <c>userId</c>.</summary>
public interface IWelcomeBonusSettings
{
    /// <summary>Le nombre de crédits de bienvenue du pays ; 0 si le pays n'en offre pas ou n'est pas réglé.</summary>
    Task<int> CreditsFor(string countryCode, CancellationToken cancellationToken);
}