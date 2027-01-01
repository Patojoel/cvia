namespace CvIa.Application.JobCatalog.Ports;

/// <summary>Ce que le suivi et la nuit disent d'une source.</summary>
/// <param name="OpenPostings">Les annonces ouvertes que ses pages portent.</param>
/// <param name="LastReadOn">La dernière nuit où sa liste a été lue.</param>
/// <param name="FailedNights">Les nuits en échec depuis, et depuis sa dernière activation.</param>
/// <param name="FailureReason">La raison du dernier de ces échecs.</param>
public sealed record SourceFigures(int OpenPostings, DateOnly? LastReadOn, int FailedNights, string? FailureReason);

public interface ISourceFiguresReader
{
    /// <summary>Une ligne par source demandée, en une seule lecture.</summary>
    Task<IReadOnlyDictionary<Guid, SourceFigures>> Read(
        IReadOnlyList<Guid> sourceIds, DateOnly today, CancellationToken cancellationToken);
}