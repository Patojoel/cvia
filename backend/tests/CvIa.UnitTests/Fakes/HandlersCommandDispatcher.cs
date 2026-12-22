using CvIa.Application.Shared;

namespace CvIa.UnitTests.Fakes;

/// <summary>Envoie chaque commande au vrai handler enregistré pour son type, comme le dispatcher, sans base ni transaction.</summary>
internal sealed class HandlersCommandDispatcher : ICommandDispatcher
{
    private readonly Dictionary<Type, Func<object, CancellationToken, Task<object>>> _handlers = [];
    private readonly List<object> _sent = [];

    public IReadOnlyList<object> Sent => _sent;

    public HandlersCommandDispatcher Register<TCommand, TResponse>(ICommandHandler<TCommand, TResponse> handler)
        where TCommand : ICommand<TResponse>
        where TResponse : notnull
    {
        _handlers[typeof(TCommand)] = async (command, ct) => await handler.Handle((TCommand)command, ct);
        return this;
    }

    public async Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken)
    {
        _sent.Add(command);
        var handle = _handlers.GetValueOrDefault(command.GetType())
            ?? throw new InvalidOperationException($"Aucun handler pour {command.GetType().Name}.");
        return (TResponse)await handle(command, cancellationToken);
    }
}