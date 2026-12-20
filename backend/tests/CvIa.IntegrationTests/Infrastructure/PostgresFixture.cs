using CvIa.IntegrationTests.Infrastructure;

using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresFixture))]

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Un vrai PostgreSQL 17 dans Docker, démarré une fois pour tous les tests du projet.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();

    public string ConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}