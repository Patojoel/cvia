namespace CvIa.Domain.Billing;

/// <summary>Donnée de référence par devise : aucun <c>userId</c>.</summary>
public interface IUsdExchangeRateRepository
{
    /// <summary>Le taux de la devise, <c>Unset</c> si elle n'en a pas, ou <c>CurrencyNotFound</c> si aucun pays ne l'utilise.</summary>
    Task<UsdExchangeRate> Get(string currency, CancellationToken cancellationToken);

    Task Save(UsdExchangeRate rate, CancellationToken cancellationToken);
}