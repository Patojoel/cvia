using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RequestGlobalCvScore;

/// <summary>UC-095 : calculer le score du CV global, gratuit.</summary>
public sealed record RequestGlobalCvScoreCommand(Guid UserId) : ICommand<RequestGlobalCvScoreResponse>;