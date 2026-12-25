using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyTailoredCv;

/// <summary>Une ligne de lecture : le CV adapté, son contenu s'il est prêt, et la fin de sa tâche.</summary>
public sealed record TailoredCvRow(
    Guid Id, Guid? OfferId, string Title, TailoredCvContent? Content, string? Outcome, string? ErrorCode, int Version, DateTimeOffset CreatedAt,
    TailoringProgress Progress, bool IsTranslation);