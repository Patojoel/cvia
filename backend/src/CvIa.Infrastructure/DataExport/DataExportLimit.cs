using CvIa.Domain.Shared.Errors;

namespace CvIa.Infrastructure.DataExport;

/// <summary>
/// Une archive à la fois pour tout le serveur : un compte bien rempli prend des dizaines de mégaoctets, et l'export est gratuit. Les autres
/// attendent un peu, puis sont invités à réessayer.
/// </summary>
internal sealed class DataExportLimit(TimeSpan maxWait) : IDisposable
{
    private readonly SemaphoreSlim _slot = new(1);

    public DataExportLimit()
        : this(TimeSpan.FromSeconds(20))
    {
    }

    public async Task<T> Run<T>(Func<Task<T>> export, CancellationToken cancellationToken)
    {
        if (!await _slot.WaitAsync(maxWait, cancellationToken))
        {
            throw new ServerBusy();
        }

        try
        {
            return await export();
        }
        finally
        {
            _slot.Release();
        }
    }

    public void Dispose() => _slot.Dispose();
}