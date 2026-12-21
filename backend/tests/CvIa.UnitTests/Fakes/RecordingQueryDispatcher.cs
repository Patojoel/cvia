using CvIa.Application.Shared;

namespace CvIa.UnitTests.Fakes;

/// <summary>Garde les queries envoyées ; la réponse est celle donnée par <see cref="Answer"/>.</summary>
internal sealed class RecordingQueryDispatcher : IQueryDispatcher
{
    private readonly List<object> _sent = [];

    public IReadOnlyList<object> Sent => _sent;

    public Func<object, object> Answer { get; set; } = _ => throw new InvalidOperationException("Aucune réponse prévue.");

    public Task<TReadModel> Send<TReadModel>(IQuery<TReadModel> query, CancellationToken cancellationToken)
    {
        _sent.Add(query);
        return Task.FromResult((TReadModel)Answer(query));
    }
}