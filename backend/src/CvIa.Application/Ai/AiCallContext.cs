namespace CvIa.Application.Ai;

/// <summary>
/// Pour qui le modèle est appelé : posé par la requête HTTP ou par le worker, lu par le journal des appels. Il suit le fil d'exécution
/// (<see cref="AsyncLocal{T}"/>) parce que les adapters du modèle sont des singletons.
/// </summary>
public sealed class AiCallContext
{
    private readonly AsyncLocal<AiCaller?> _current = new();

    public AiCaller? Current => _current.Value;

    /// <summary>Vaut jusqu'à la fin de la portée, et pour tout ce qu'elle appelle.</summary>
    public IDisposable For(Guid userId, Guid? jobId = null, IReadOnlyDictionary<string, string>? prompts = null)
    {
        var previous = _current.Value;
        _current.Value = new AiCaller(userId, jobId, prompts);
        return new Restore(this, previous);
    }

    /// <summary>
    /// UC-120 : la lecture d'une annonce n'est au compte de personne. Le pays est celui de la source, la tâche et ses consignes restent.
    /// </summary>
    public IDisposable ForSource(string countryCode, Guid jobId)
    {
        var previous = _current.Value;
        _current.Value = new AiCaller(null, jobId, previous?.Prompts, countryCode);
        return new Restore(this, previous);
    }

    private sealed class Restore(AiCallContext context, AiCaller? previous) : IDisposable
    {
        public void Dispose() => context._current.Value = previous;
    }
}

/// <summary>
/// Le compte s'il y en a un, sinon le pays, et la tâche s'il y en a une : ses appels forment une seule action. <paramref name="Prompts"/> : les versions de consignes
/// que la tâche garde jusqu'à sa fin (UC-084 R3).
/// </summary>
public sealed record AiCaller(
    Guid? UserId, Guid? JobId, IReadOnlyDictionary<string, string>? Prompts, string? CountryCode = null);