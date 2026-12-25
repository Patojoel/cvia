using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.RequestTailoredCvScore;

/// <summary>UC-094 : calculer le score d'un CV adapté face à son offre, gratuit.</summary>
public sealed record RequestTailoredCvScoreCommand(Guid UserId, Guid TailoredCvId) : ICommand<RequestTailoredCvScoreResponse>;