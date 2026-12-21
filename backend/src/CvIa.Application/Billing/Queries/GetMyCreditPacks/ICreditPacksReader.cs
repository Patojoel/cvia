namespace CvIa.Application.Billing.Queries.GetMyCreditPacks;

public interface ICreditPacksReader
{
    Task<CreditPacksReadModel> ForCountry(string countryCode, CancellationToken cancellationToken);
}