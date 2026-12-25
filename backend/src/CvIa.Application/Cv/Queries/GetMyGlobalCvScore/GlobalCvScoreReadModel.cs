using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyGlobalCvScore;

/// <summary>
/// UC-095 : la note du CV global sur 100, ses neuf parties et ce qui est à reprendre. <see cref="Status"/> : <c>none</c>, <c>computing</c>,
/// <c>ready</c>, <c>outdated</c> ou <c>failed</c>. <see cref="LastValue"/> : la dernière note connue quand celle du moment n'est pas prête.
/// </summary>
public sealed record GlobalCvScoreReadModel(
    string Status, int? LastValue, int? Value, IReadOnlyList<CvQualityPart> Parts, IReadOnlyList<CvWeakness> Weaknesses);