using CvIa.Domain.Shared;

namespace CvIa.Domain.Portfolios;

/// <summary>
/// UC-102 : la description d'un projet proposée par une tâche IA (<see cref="JobId"/>). Elle n'est jamais écrite dans le portfolio par le
/// serveur : le candidat la relit, la corrige et l'enregistre lui-même (R3).
/// </summary>
public sealed class ProjectDescription : AggregateRoot
{
    private ProjectDescription(Guid id, Guid userId, Guid jobId)
        : base(id)
    {
        UserId = userId;
        JobId = jobId;
    }

    private ProjectDescription(Guid id, Guid userId, Guid jobId, string? text)
        : base(id, version: 0)
    {
        UserId = userId;
        JobId = jobId;
        Text = text;
    }

    public Guid UserId { get; }

    public Guid JobId { get; }

    /// <summary><c>null</c> tant que la tâche n'a pas abouti.</summary>
    public string? Text { get; private set; }

    public static ProjectDescription Request(Guid id, Guid userId, Guid jobId) => new(id, userId, jobId);

    public static ProjectDescription Restore(Guid id, Guid userId, Guid jobId, string? text) => new(id, userId, jobId, text);

    /// <summary>Le texte déjà vérifié (<see cref="PortfolioRules.CheckDescription"/>).</summary>
    public void Fill(string text) => Text = text;
}

public interface IProjectDescriptionRepository
{
    Task<ProjectDescription?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    Task Save(ProjectDescription description, CancellationToken cancellationToken);

    Task DeleteAll(Guid userId, CancellationToken cancellationToken);
}