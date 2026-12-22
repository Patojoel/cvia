using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.ConfirmCvImport;

/// <summary>UC-034 R9 : le candidat a vérifié et corrigé l'import ; il devient son CV global (gratuit).</summary>
public sealed record ConfirmCvImportCommand(Guid UserId, Guid ImportId, CvDocument Document) : ICommand<ConfirmCvImportResponse>;