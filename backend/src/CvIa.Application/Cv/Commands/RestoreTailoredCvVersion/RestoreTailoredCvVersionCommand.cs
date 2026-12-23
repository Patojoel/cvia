using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RestoreTailoredCvVersion;

/// <summary>UC-065 R3 : revenir à une version d'un CV adapté (une nouvelle version, copie de celle-ci).</summary>
public sealed record RestoreTailoredCvVersionCommand(Guid UserId, Guid TailoredCvId, Guid VersionId) : ICommand<RestoreTailoredCvVersionResponse>;