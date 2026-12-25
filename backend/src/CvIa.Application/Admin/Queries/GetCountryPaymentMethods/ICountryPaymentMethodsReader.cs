namespace CvIa.Application.Admin.Queries.GetCountryPaymentMethods;

public interface ICountryPaymentMethodsReader
{
    /// <summary><c>null</c> si le pays n'a pas de réglages de recharge.</summary>
    Task<CountryPaymentMethodsReadModel?> Find(string countryCode, CancellationToken cancellationToken);
}