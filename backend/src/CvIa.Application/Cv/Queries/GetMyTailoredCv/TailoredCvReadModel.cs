using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyTailoredCv;

/// <summary>
/// Un CV adapté. <see cref="Status"/> : <c>generating</c>, <c>ready</c> ou <c>failed</c> (avec <see cref="ErrorCode"/>). Prêt : le document,
/// sa langue, le score avant et après, et les compétences de l'offre encore absentes (<see cref="Missing"/>, CVA-03), le CV global d'origine et les changements (UC-069 R10 ; <c>null</c> pour un ancien CV adapté).
/// </summary>
public sealed record TailoredCvReadModel(
    Guid Id,
    Guid OfferId,
    string Title,
    string Status,
    string? ErrorCode,
    CvDocument? Document,
    string? Language,
    int? ScoreBefore,
    int? ScoreAfter,
    IReadOnlyList<string> Missing,
    int Version,
    DateTimeOffset CreatedAt,
    TailoringProgress? Progress = null,
    CvDocument? Original = null,
    IReadOnlyList<TailoringChange>? Changes = null);

/// <summary>
/// UC-069 R9 : l'adaptation en cours. <see cref="Steps"/> : les étapes terminées (<c>profile</c>, <c>experiences</c>, <c>skills</c>). Le texte
/// ne se lit qu'une fois le CV prêt et payé.
/// </summary>
public sealed record TailoringProgress(IReadOnlyList<string> Steps);