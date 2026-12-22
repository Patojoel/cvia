namespace CvIa.Application.Cv.Commands.RewriteText;

/// <summary>La proposition, en lignes ; le candidat l'accepte, la modifie ou la refuse (CVG-04).</summary>
public sealed record RewriteTextResponse(IReadOnlyList<string> Lines);