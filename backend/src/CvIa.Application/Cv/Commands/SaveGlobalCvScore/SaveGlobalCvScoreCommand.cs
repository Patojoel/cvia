using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveGlobalCvScore;

/// <summary>UC-095 : le résultat d'une tâche <c>cv.score_global</c>, avec l'empreinte du CV noté.</summary>
public sealed record SaveGlobalCvScoreCommand(Guid UserId, Guid GlobalCvId, Guid JobId, Assessed<CvQuality> Score) : ICommand<SaveGlobalCvScoreResponse>;