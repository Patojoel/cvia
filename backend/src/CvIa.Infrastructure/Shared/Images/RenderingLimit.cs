using CvIa.Domain.Shared.Errors;

namespace CvIa.Infrastructure.Shared.Images;

/// <summary>
/// Les images refaites et les fichiers mis en page passent ici, quelques-uns à la fois pour tout le serveur : chacun peut prendre des
/// dizaines de mégaoctets, et une page publique se demande sans compte.
/// </summary>
internal sealed class RenderingLimit : IDisposable
{
    private const int AtOnce = 3;

    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(20);

    private readonly SemaphoreSlim _slots = new(AtOnce);

    public async Task<T> Run<T>(Func<T> render, CancellationToken cancellationToken)
    {
        if (!await _slots.WaitAsync(MaxWait, cancellationToken))
        {
            throw new ServerBusy();
        }

        try
        {
            return render();
        }
        finally
        {
            _slots.Release();
        }
    }

    public void Dispose() => _slots.Dispose();
}