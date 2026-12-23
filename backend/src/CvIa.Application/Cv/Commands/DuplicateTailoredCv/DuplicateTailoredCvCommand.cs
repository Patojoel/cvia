using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.DuplicateTailoredCv;

/// <summary>UC-061 R2 : dupliquer un CV adapté prêt, gratuitement ; l'id de la copie vient du front.</summary>
public sealed record DuplicateTailoredCvCommand(Guid UserId, Guid TailoredCvId, Guid CopyId) : ICommand<DuplicateTailoredCvResponse>;