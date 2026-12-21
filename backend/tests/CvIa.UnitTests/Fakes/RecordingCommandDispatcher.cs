using CvIa.Application.Shared;

namespace CvIa.UnitTests.Fakes;

/// <summary>Garde les commandes envoyées ; la réponse est celle donnée par <see cref="Answer"/>.</summary>
internal sealed class RecordingCommandDispatcher : ICommandDispatcher
{
    private readonly List<object> _sent = [];

    public IReadOnlyList<object> Sent => _sent;

    public Func<object, object> Answer { get; set; } = _ => throw new InvalidOperationException("Aucune réponse prévue.");

    public Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken)
    {
        _sent.Add(command);
        return Task.FromResult((TResponse)Answer(command));
    }
}