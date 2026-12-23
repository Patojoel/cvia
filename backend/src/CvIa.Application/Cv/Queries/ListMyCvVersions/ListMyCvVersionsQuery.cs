using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.ListMyCvVersions;

/// <summary>UC-065 : les versions d'un CV adapté (<paramref name="Letter"/> faux) ou de sa lettre.</summary>
public sealed record ListMyCvVersionsQuery(Guid UserId, Guid TailoredCvId, bool Letter) : IQuery<IReadOnlyList<CvVersionSummary>>;