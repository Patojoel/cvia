using CvIa.Domain.Ai;

namespace CvIa.UnitTests.Fakes;

internal sealed class InMemoryActivePromptVersions : IActivePromptVersionRepository
{
    public ActivePromptVersion? Stored { get; set; }

    public List<ActivePromptVersion> Saved { get; } = [];

    public Task<ActivePromptVersion> Get(string family, CancellationToken cancellationToken) =>
        Task.FromResult(Stored?.Family == family ? Stored : ActivePromptVersion.Unset(family));

    public Task Save(ActivePromptVersion active, CancellationToken cancellationToken)
    {
        Saved.Add(active);
        return Task.CompletedTask;
    }
}