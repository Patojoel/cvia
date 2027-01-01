using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CvIa.IntegrationTests.Persistence;

/// <summary>UC-119 R3 : la base ne garde un site qu'une fois par pays, même si deux imports se croisent.</summary>
public sealed class JobSourceRepositoryTests(PostgresFixture postgres)
{
    private static readonly Guid Admin = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_same_site_cannot_be_written_twice_for_one_country()
    {
        await using var factory = new CvIaApiFactory(await postgres.CreateMigratedDatabase());
        await Add(factory, "https://a.exemple.test");

        await Assert.ThrowsAnyAsync<ConflictError>(() => Add(factory, "http://www.a.exemple.test/"));
    }

    // Comme deux imports lancés ensemble : aucun des deux n'a vu le site de l'autre.
    private static async Task Add(CvIaApiFactory factory, string url)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var sources = services.GetRequiredService<IJobSourceRepository>();
        var ids = services.GetRequiredService<IIdGenerator>();
        var import = PreparedCountry.Prepare("CM", 1)
            .Import([new SourceListRow(SiteUrl: url, CountryCode: "CM")], new HashSet<string>(), false, Admin, ids.NewId, DateTimeOffset.UnixEpoch);

        await sources.Add(import.Added, Ct);
        try
        {
            await services.GetRequiredService<CvIaDbContext>().SaveChangesAsync(Ct);
        }
        catch (DbUpdateException error) when (error.InnerException is Npgsql.PostgresException { SqlState: "23505" })
        {
            throw new UniqueConstraintConflict();
        }
    }
}