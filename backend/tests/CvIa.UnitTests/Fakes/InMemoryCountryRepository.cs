using CvIa.Domain.Identity;

namespace CvIa.UnitTests.Fakes;

internal sealed class InMemoryCountryRepository(params Country[] countries) : ICountryRepository
{
    public Task<Country?> Find(string code, CancellationToken cancellationToken) =>
        Task.FromResult(countries.FirstOrDefault(country => country.Code == code));

    public Task Save(Country country, CancellationToken cancellationToken) => Task.CompletedTask;
}