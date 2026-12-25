namespace CvIa.Application.Cv.Commands.RequestTailoredCvScore;

/// <summary>Le calcul demandé. <see cref="JobId"/> : sa tâche, ou <c>null</c> si le score est déjà là.</summary>
public sealed record RequestTailoredCvScoreResponse(Guid TailoredCvId, Guid? JobId);