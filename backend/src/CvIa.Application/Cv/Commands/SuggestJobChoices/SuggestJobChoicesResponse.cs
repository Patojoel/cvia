namespace CvIa.Application.Cv.Commands.SuggestJobChoices;

/// <summary>Trois listes vides : rien à proposer, le candidat écrit ses réponses (R8).</summary>
public sealed record SuggestJobChoicesResponse(IReadOnlyList<string> Tasks, IReadOnlyList<string> Skills, IReadOnlyList<string> Degrees);