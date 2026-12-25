using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveTailoredCvScore;

/// <summary>UC-094 : le résultat d'une tâche <c>cv.score_tailored</c>, avec l'empreinte du CV et de l'offre notés.</summary>
public sealed record SaveTailoredCvScoreCommand(Guid UserId, Guid TailoredCvId, Guid JobId, Assessed<TailoredCvScore> Score)
    : ICommand<SaveTailoredCvScoreResponse>;