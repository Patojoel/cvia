namespace CvIa.Application.Cv.Commands.EditGlobalCv;

/// <summary>La nouvelle version, à renvoyer au prochain enregistrement, et l'heure d'enregistrement.</summary>
public sealed record EditGlobalCvResponse(int Version, DateTimeOffset UpdatedAt);