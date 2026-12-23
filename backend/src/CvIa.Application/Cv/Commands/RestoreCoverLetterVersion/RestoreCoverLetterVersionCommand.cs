using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RestoreCoverLetterVersion;

/// <summary>UC-065 : revenir à une version de la lettre (une nouvelle version, copie de celle-ci).</summary>
public sealed record RestoreCoverLetterVersionCommand(Guid UserId, Guid TailoredCvId, Guid VersionId) : ICommand<RestoreCoverLetterVersionResponse>;