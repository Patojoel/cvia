using CvIa.Infrastructure;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CvIa.IntegrationTests.Persistence;

public sealed class MigrationsTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Migrations_cover_the_model()
    {
        await using var scope = CvIaServices(postgres.ConnectionString).CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();

        Assert.False(db.Database.HasPendingModelChanges(), "Le modèle a changé sans migration : lance dotnet ef migrations add.");
    }

    [Fact]
    public async Task Every_migration_applies_on_an_empty_database()
    {
        var emptyDatabase = new NpgsqlConnectionStringBuilder(postgres.ConnectionString)
        {
            Database = $"cvia_{Guid.CreateVersion7():N}",
        }.ConnectionString;
        await using var scope = CvIaServices(emptyDatabase).CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        var cancellationToken = TestContext.Current.CancellationToken;

        await db.Database.MigrateAsync(cancellationToken);

        var applied = await db.Database.GetAppliedMigrationsAsync(cancellationToken);
        Assert.NotEmpty(applied);
        Assert.Equal(db.Database.GetMigrations(), applied);
    }

    /// <summary>Le vrai câblage de l'API (AddInfrastructure), pointé sur la base de test.</summary>
    private static ServiceProvider CvIaServices(string connectionString)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:CvIa"] = connectionString })
            .Build();

        return new ServiceCollection()
            .AddLogging()
            .AddInfrastructure(configuration)
            .BuildServiceProvider();
    }
}