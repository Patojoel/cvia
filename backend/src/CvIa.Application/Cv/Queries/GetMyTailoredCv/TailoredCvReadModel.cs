using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyTailoredCv;

/// <summary>
/// Un CV adapté. <see cref="Status"/> : <c>generating</c>, <c>ready</c> ou <c>failed</c> (avec <see cref="ErrorCode"/>). Prêt : le document,
/// sa langue, le score avant et après (<c>null</c> : à calculer, UC-094), le CV global d'origine et les changements (UC-069 R10 ; <c>null</c> pour un ancien CV adapté).
/// </summary>
public sealed record TailoredCvReadModel(
    Guid Id,
    Guid? OfferId,
    string Title,
    string Status,
    string? ErrorCode,
    CvDocument? Document,
    string? Language,
    int? ScoreBefore,
    int? ScoreAfter,
    int Version,
    DateTimeOffset CreatedAt,
    TailoringProgress? Progress = null,
    CvDocument? Original = null,
    IReadOnlyList<TailoringChange>? Changes = null,
    bool IsTranslation = false)
{
    /// <summary>UC-108 R6 : les sites que l'offre demande et qu'aucun lien du CV ne porte (<c>github</c>, <c>portfolio</c>…).</summary>
    public IReadOnlyList<string> AskedLinks { get; init; } = [];
}

/// <summary>
/// UC-069 R9 : l'adaptation en cours. <see cref="Steps"/> : les étapes terminées (<c>profile</c>, <c>experiences</c>, <c>skills</c>). Le texte
/// ne se lit qu'une fois le CV prêt et payé.
/// </summary>
public sealed record TailoringProgress(IReadOnlyList<string> Steps);