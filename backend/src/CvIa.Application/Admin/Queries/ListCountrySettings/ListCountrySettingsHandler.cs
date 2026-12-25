using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.ListCountrySettings;

public sealed class ListCountrySettingsHandler(IListCountrySettingsReader reader)
    : IQueryHandler<ListCountrySettingsQuery, CountrySettingsReadModel>
{
    public async Task<CountrySettingsReadModel> Handle(ListCountrySettingsQuery query, CancellationToken cancellationToken) =>
        new(await reader.All(cancellationToken));
}