using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Queries.GetMyProjectDescription;

public sealed record GetMyProjectDescriptionQuery(Guid UserId, Guid DescriptionId) : IQuery<ProjectDescriptionReadModel>;

/// <summary>UC-102 : la proposition. <see cref="Status"/> : <c>writing</c>, <c>ready</c> ou <c>failed</c> (avec <see cref="ErrorCode"/>).</summary>
public sealed record ProjectDescriptionReadModel(Guid Id, string Status, string? ErrorCode, string? Text);

/// <summary>Une demande et la fin de sa tâche (<see cref="Outcome"/> <c>null</c> : en cours).</summary>
public sealed record ProjectDescriptionRow(Guid Id, string? Text, string? Outcome, string? ErrorCode);

public interface IMyProjectDescriptionReader
{
    Task<ProjectDescriptionRow?> Find(Guid userId, Guid descriptionId, CancellationToken cancellationToken);
}