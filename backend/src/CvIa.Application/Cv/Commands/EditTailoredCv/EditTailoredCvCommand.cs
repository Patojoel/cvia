using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.EditTailoredCv;

/// <summary>UC-064 R1 : enregistrer le document modifié d'un CV adapté, gratuitement, avec la version lue.</summary>
public sealed record EditTailoredCvCommand(Guid UserId, Guid TailoredCvId, int Version, CvDocument Document) : ICommand<EditTailoredCvResponse>;