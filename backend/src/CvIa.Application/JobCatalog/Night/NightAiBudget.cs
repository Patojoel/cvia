using CvIa.Domain.Ai.Errors;

namespace CvIa.Application.JobCatalog.Night;

/// <summary>Les appels à l'IA d'une nuit, ratés compris : les annonces lues, et les titres rangés par métier, comptés à part.</summary>
public sealed record NightAiCalls(int Readings, int Classifications);

/// <summary>
/// UC-120 R14 : les appels à l'IA d'une nuit. Chacun compte, raté compris ; deux à la fois ; après 3 pannes de suite, plus aucun. Une
/// source n'a qu'une part des lectures : sinon un site qui change tout chaque nuit priverait les autres, tous les jours. Un appel refusé
/// est une IA absente : l'annonce attend.
/// </summary>
public sealed class NightAiBudget(NightAiCalls left, int readingsPerSource) : IDisposable
{
    /// <summary>50 titres par appel, d'une seule source : environ 21 FCFA au plus.</summary>
    public const int MaxClassifications = 30;

    private const int FewestPerSource = 60;
    private const int MaxFailuresInARow = 3;
    private const int AtOnce = 2;

    private readonly SemaphoreSlim _slots = new(AtOnce);
    private readonly Lock _count = new();
    private readonly Dictionary<Guid, int> _readBySource = [];
    private int _readings = left.Readings;
    private int _classifications = left.Classifications;
    private int _failures;

    public static NightAiBudget Of(int maxReadings, NightAiCalls used, int sources)
    {
        ArgumentNullException.ThrowIfNull(used);
        return new NightAiBudget(
            new NightAiCalls(Math.Max(0, maxReadings - used.Readings), Math.Max(0, MaxClassifications - used.Classifications)),
            Math.Max(FewestPerSource, maxReadings / Math.Max(1, sources)));
    }

    public Task<T> Read<T>(Guid sourceId, Func<CancellationToken, Task<T>> call, CancellationToken cancellationToken) =>
        Ask(
            () =>
            {
                var read = _readBySource.GetValueOrDefault(sourceId);
                if (_readings <= 0 || read >= readingsPerSource)
                {
                    return false;
                }

                _readings--;
                _readBySource[sourceId] = read + 1;
                return true;
            },
            call,
            cancellationToken);

    public Task<T> Classify<T>(Func<CancellationToken, Task<T>> call, CancellationToken cancellationToken) =>
        Ask(() => _classifications-- > 0, call, cancellationToken);

    private async Task<T> Ask<T>(Func<bool> take, Func<CancellationToken, Task<T>> call, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);
        await _slots.WaitAsync(cancellationToken);
        try
        {
            lock (_count)
            {
                if (_failures >= MaxFailuresInARow || !take())
                {
                    throw new AiUnavailable();
                }
            }

            try
            {
                var answer = await call(cancellationToken);
                Note(isFailure: false);
                return answer;
            }
            catch (AiUnavailable)
            {
                Note(isFailure: true);
                throw;
            }
        }
        finally
        {
            _slots.Release();
        }
    }

    private void Note(bool isFailure)
    {
        lock (_count)
        {
            _failures = isFailure ? _failures + 1 : 0;
        }
    }

    public void Dispose() => _slots.Dispose();
}