namespace CvIa.Application.Cv.Commands.RequestGlobalCvScore;

/// <summary>Le calcul demandé. <see cref="JobId"/> : sa tâche, ou <c>null</c> si le score est déjà là.</summary>
public sealed record RequestGlobalCvScoreResponse(Guid GlobalCvId, Guid? JobId);