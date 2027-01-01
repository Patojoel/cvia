using System.Collections.Concurrent;
using System.Reflection;

using CvIa.Application.Cv.Ports;
using CvIa.Domain.Ai.Errors;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Le vrai assistant de test (scripté), sauf pour les appels mis en panne : ils répondent comme un fournisseur qui ne répond pas.</summary>
public class InterruptibleCvAssistant : DispatchProxy
{
    private ICvAssistant _inner = null!;

    /// <summary>Les méthodes en panne, par leur nom.</summary>
    public HashSet<string> Down { get; } = [];

    /// <summary>Les appels reçus, pannes comprises.</summary>
    public ConcurrentQueue<(string Method, object?[] Arguments)> Calls { get; } = [];

    public static ICvAssistant Around(ICvAssistant inner)
    {
        var proxy = Create<ICvAssistant, InterruptibleCvAssistant>();
        ((InterruptibleCvAssistant)(object)proxy)._inner = inner;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        Calls.Enqueue((targetMethod!.Name, args ?? []));
        return Down.Contains(targetMethod.Name) ? throw new AiUnavailable() : targetMethod.Invoke(_inner, args);
    }
}