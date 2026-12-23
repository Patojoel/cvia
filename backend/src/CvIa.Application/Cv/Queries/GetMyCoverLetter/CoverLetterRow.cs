namespace CvIa.Application.Cv.Queries.GetMyCoverLetter;

/// <summary>Une ligne de lecture : la lettre, son dernier texte et la fin de sa dernière tâche.</summary>
public sealed record CoverLetterRow(
    Guid TailoredCvId, string Tone, string Language, string? Body, string? Outcome, string? ErrorCode, int Version, DateTimeOffset UpdatedAt);