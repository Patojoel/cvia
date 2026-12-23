namespace CvIa.Application.Cv.Commands.EditCoverLetter;

/// <summary>La lettre enregistrée et sa nouvelle version (à renvoyer à la retouche suivante).</summary>
public sealed record EditCoverLetterResponse(Guid TailoredCvId, int Version);