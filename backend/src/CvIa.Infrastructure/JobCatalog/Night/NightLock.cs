using Npgsql;

namespace CvIa.Infrastructure.JobCatalog.Night;

/// <summary>
/// UC-120 R1 : un seul passage à la fois. Un verrou PostgreSQL sur une connexion à lui, hors du pool ; perdue, le passage s'arrête.
/// </summary>
internal sealed class NightLock(NpgsqlConnection connection) : IAsyncDisposable
{
    private readonly SemaphoreSlim _one = new(1);

    public static async Task<NightLock?> TryTake(string connectionString, CancellationToken cancellationToken)
    {
        var connection = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT pg_try_advisory_lock(hashtext('job-catalog.night'))", connection);
            if (await command.ExecuteScalarAsync(cancellationToken) is true)
            {
                return new NightLock(connection);
            }
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }

        await connection.DisposeAsync();
        return null;
    }

    public async Task<bool> IsHeld(CancellationToken cancellationToken)
    {
        await _one.WaitAsync(cancellationToken);
        try
        {
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync(cancellationToken);
            return true;
        }
        catch (Exception error) when (error is NpgsqlException or InvalidOperationException)
        {
            return false;
        }
        finally
        {
            _one.Release();
        }
    }

    // La connexion fermée rend le verrou.
    public async ValueTask DisposeAsync()
    {
        await connection.DisposeAsync();
        _one.Dispose();
    }
}