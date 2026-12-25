namespace CvIa.Application.Admin.Queries.GetCountryCreditPacks;

public interface ICountryCreditPacksReader
{
    /// <summary><c>null</c> si le pays n'a pas de réglages de recharge.</summary>
    Task<CountryCreditPacksReadModel?> Find(string countryCode, CancellationToken cancellationToken);
}