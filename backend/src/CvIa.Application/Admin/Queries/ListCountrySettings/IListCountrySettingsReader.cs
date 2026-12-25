namespace CvIa.Application.Admin.Queries.ListCountrySettings;

public interface IListCountrySettingsReader
{
    Task<IReadOnlyList<CountrySettingsRow>> All(CancellationToken cancellationToken);
}