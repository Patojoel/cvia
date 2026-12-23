using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveTailoredCv;

/// <summary>Le résultat de la tâche <c>cv.tailor</c> : le contenu du CV adapté, vérifié.</summary>
public sealed record SaveTailoredCvCommand(Guid UserId, Guid TailoredCvId, Guid JobId, TailoredCvContent Content)
    : ICommand<SaveTailoredCvResponse>;