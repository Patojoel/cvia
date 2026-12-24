using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.CreateGlobalCv;

/// <summary>UC-038 : crée le CV global avec les réponses du candidat, sans IA et sans crédit. L'id vient du front.</summary>
public sealed record CreateGlobalCvCommand(Guid UserId, Guid GlobalCvId, CvDocument Document) : ICommand<CreateGlobalCvResponse>;