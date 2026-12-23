namespace CvIa.Application.Cv.Queries.ListMyCvVersions;

/// <summary>
/// UC-065 : une version d'un CV adapté ou de sa lettre, la plus récente en premier (c'est l'actuelle). <see cref="Reason"/> : generated,
/// copied, edited, restored ou updated ; <see cref="Tone"/> : celui d'une lettre, sinon vide.
/// </summary>
public sealed record CvVersionSummary(Guid Id, string Reason, string Tone, DateTimeOffset CreatedAt);