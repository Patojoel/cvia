using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyTailoredCv;

/// <summary>
/// Un CV adapté. <see cref="Status"/> : <c>generating</c>, <c>ready</c> ou <c>failed</c> (avec <see cref="ErrorCode"/>). Prêt : le document,
/// sa langue, le score avant et après, et les compétences de l'offre encore absentes (<see cref="Missing"/>, CVA-03).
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
    DateTimeOffset CreatedAt);