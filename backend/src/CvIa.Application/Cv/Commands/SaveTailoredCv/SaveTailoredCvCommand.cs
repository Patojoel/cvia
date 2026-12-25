using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveTailoredCv;

/// <summary>
/// Le résultat de la tâche <c>cv.tailor</c> : le contenu du CV adapté, vérifié, et son score (UC-094) s'il est connu. Un renommage au même moment ne le perd pas : la commande se
/// rejoue sans rappeler l'assistant.
/// </summary>
public sealed record SaveTailoredCvCommand(Guid UserId, Guid TailoredCvId, Guid JobId, TailoredCvContent Content, Assessed<TailoredCvScore>? Score)
    : ICommand<SaveTailoredCvResponse>, IRetriedOnConcurrencyConflict;