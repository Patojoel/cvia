using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.ListMyTailoredCvs;

/// <summary>UC-061 R1 : mes CV adaptés, les plus récents en haut.</summary>
public sealed record ListMyTailoredCvsQuery(Guid UserId) : IQuery<IReadOnlyList<TailoredCvSummary>>;