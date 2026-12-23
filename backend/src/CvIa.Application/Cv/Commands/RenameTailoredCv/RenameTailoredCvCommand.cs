using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RenameTailoredCv;

/// <summary>UC-061 R2 : renommer un CV adapté (1 à 60 caractères), avec la version lue.</summary>
public sealed record RenameTailoredCvCommand(Guid UserId, Guid TailoredCvId, int Version, string Title) : ICommand<RenameTailoredCvResponse>;