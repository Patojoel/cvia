namespace CvIa.Domain.Billing;

/// <summary>Les réglages de recharge d'un pays : donnée de référence, sans <c>userId</c>, modifiée par l'admin seul.</summary>
public interface IBillingCountryRepository
{
    /// <summary>Les réglages du pays, ou <c>BillingCountryNotFound</c>.</summary>
    Task<BillingCountry> Get(string countryCode, CancellationToken cancellationToken);

    Task Save(BillingCountry country, CancellationToken cancellationToken);
}