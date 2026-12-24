using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;

using Npgsql;

using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresFixture))]

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Un vrai PostgreSQL 17 dans Docker, démarré une fois pour tous les tests du projet.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17")
        .WithCommand("-c", "max_connections=1000") // une base et un pool de connexions par classe de test
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    /// <summary>Une base neuve, créée par les vraies migrations : chaque classe de test a la sienne.</summary>
    public async Task<string> CreateMigratedDatabase()
    {
        var connectionString = new NpgsqlConnectionStringBuilder(ConnectionString)
        {
            Database = $"cvia_{Guid.CreateVersion7():N}",
            // Le pool d'un test fini se vide vite : gardées 5 minutes, ces connexions dépassent la limite du serveur.
            ConnectionIdleLifetime = 10,
            ConnectionPruningInterval = 5,
        }.ConnectionString;
        var options = new DbContextOptionsBuilder<CvIaDbContext>().UseNpgsql(connectionString).UseSnakeCaseNamingConvention().Options;
        await using var db = new CvIaDbContext(options);
        await db.Database.MigrateAsync();
        return connectionString;
    }

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}