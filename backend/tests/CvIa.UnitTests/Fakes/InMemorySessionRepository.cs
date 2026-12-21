using CvIa.Domain.Identity;

namespace CvIa.UnitTests.Fakes;

internal sealed class InMemorySessionRepository : ISessionRepository
{
    private readonly List<SessionSnapshot> _saved = [];

    public IReadOnlyList<SessionSnapshot> Saved => _saved;

    public Task Save(Session session, CancellationToken cancellationToken)
    {
        _saved.Add(session.ToSnapshot());
        return Task.CompletedTask;
    }
}