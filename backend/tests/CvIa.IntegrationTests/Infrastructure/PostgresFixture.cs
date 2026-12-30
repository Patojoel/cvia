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
    /// <summary>Migrée une seule fois ; la base de chaque test en est une copie.</summary>
    private const string Template = "cvia_template";

    /// <summary>
    /// Une base et un pool de connexions par classe de test. Un conteneur n'a que 64 Mo de mémoire partagée : deux requêtes parallèles la
    /// remplissent et le serveur redémarre, donc aucune. Rien n'est à garder après une coupure : la base disparaît avec le conteneur.
    /// </summary>
    private static readonly string[] Settings =
    [
        "max_connections=1000",
        "max_parallel_workers_per_gather=0",
        "max_parallel_maintenance_workers=0",
        "fsync=off",
        "synchronous_commit=off",
        "full_page_writes=off",
    ];

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17")
        .WithCommand([.. Settings.SelectMany(setting => new[] { "-c", setting })])
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    /// <summary>Une base neuve, copie de celle que les vraies migrations ont créée : chaque classe de test a la sienne.</summary>
    /// <param name="simulatedPayments">
    /// Les migrations posent l'agrégateur réel (Notch Pay) ; les tests passent par le simulateur, et c'est le seul endroit qui le remet.
    /// </param>
    public async Task<string> CreateMigratedDatabase(bool simulatedPayments = true)
    {
        var connectionString = new NpgsqlConnectionStringBuilder(ConnectionString)
        {
            Database = $"cvia_{Guid.CreateVersion7():N}",
            // Le pool d'un test fini se vide vite : gardées 5 minutes, ces connexions dépassent la limite du serveur.
            ConnectionIdleLifetime = 10,
            ConnectionPruningInterval = 5,
        }.ConnectionString;
        await Execute(ConnectionString, $"CREATE DATABASE {new NpgsqlConnectionStringBuilder(connectionString).Database} TEMPLATE {Template}");
        if (simulatedPayments)
        {
            await Execute(connectionString, "UPDATE payment_methods SET provider = 'simulator'");
        }

        return connectionString;
    }

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        // Sans pool : PostgreSQL refuse de copier une base où une connexion reste ouverte.
        var template = new NpgsqlConnectionStringBuilder(ConnectionString) { Database = Template, Pooling = false }.ConnectionString;
        await using var db = new CvIaDbContext(new DbContextOptionsBuilder<CvIaDbContext>().UseNpgsql(template).UseSnakeCaseNamingConvention().Options);
        await db.Database.MigrateAsync();
    }

    private static async Task Execute(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}