namespace CvIa.Application.Cv.Queries.ListMyCvVersions;

public interface IMyCvVersionsReader
{
    /// <summary><c>null</c> si le CV adapté (ou sa lettre) n'existe pas pour ce compte.</summary>
    Task<IReadOnlyList<CvVersionSummary>?> List(Guid userId, Guid tailoredCvId, bool letter, CancellationToken cancellationToken);
}