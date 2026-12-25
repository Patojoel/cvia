namespace CvIa.Application.Billing.Queries.GetMyCreditPacks;

public interface ICreditPacksReader
{
    /// <summary>Les packs en vente du pays, nommés dans la langue donnée (<c>fr</c> ou <c>en</c>).</summary>
    Task<CreditPacksReadModel> ForCountry(string countryCode, string language, CancellationToken cancellationToken);
}