using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries;

/// <summary>Une ligne de lecture : le dernier score calculé, ce qui a été demandé et la fin de sa tâche.</summary>
public sealed record CvAssessmentRow<T>(string SourceHash, bool HasJob, Assessed<T>? Result, string? Outcome)
    where T : class;

/// <summary>
/// UC-094, UC-095 : où en est un score. <c>none</c> : jamais demandé ; <c>computing</c> ; <c>ready</c> ; <c>outdated</c> : le CV ou l'offre a changé ;
/// <c>failed</c> : l'IA n'a pas répondu.
/// </summary>
public static class CvScoreStatus
{
    public const string Ready = "ready";

    public static string Of<T>(CvAssessmentRow<T>? row, string currentHash)
        where T : class =>
        row is null ? "none"
        : row.Result?.SourceHash == currentHash ? Ready
        : row.SourceHash != currentHash ? "outdated"
        : row is { HasJob: true, Outcome: null } ? "computing" : "failed";
}