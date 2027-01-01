using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Night;

/// <summary>Une nuit en cours : sa date, ses appels à l'IA restants et son seul écrivain.</summary>
public sealed class NightRun(DateOnly night, NightAiBudget budget) : IDisposable
{
    private static readonly TimeSpan WriteTimeout = TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _writer = new(1);

    public DateOnly Night => night;

    public NightAiBudget Budget => budget;

    /// <summary>
    /// Une écriture à la fois, pour ne pas gêner les candidats. Sans le jeton de la nuit : une lecture payée s'écrit même quand le
    /// passage s'arrête.
    /// </summary>
    public async Task<T> Write<T>(ICommandDispatcher commands, ICommand<T> command)
    {
        ArgumentNullException.ThrowIfNull(commands);
        using var timeout = new CancellationTokenSource(WriteTimeout);
        await _writer.WaitAsync(timeout.Token);
        try
        {
            return await commands.Send(command, timeout.Token);
        }
        finally
        {
            _writer.Release();
        }
    }

    public void Dispose()
    {
        _writer.Dispose();
        budget.Dispose();
    }
}