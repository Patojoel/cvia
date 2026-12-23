using CvIa.Application.Cv.Queries.ListMyTailoredCvs;
using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.ListMyTailoredCvUpdates;

/// <summary>UC-067 R1 : les CV adaptés prêts qui n'ont pas encore les ajouts ou changements du CV global.</summary>
public sealed record ListMyTailoredCvUpdatesQuery(Guid UserId) : IQuery<IReadOnlyList<TailoredCvSummary>>;