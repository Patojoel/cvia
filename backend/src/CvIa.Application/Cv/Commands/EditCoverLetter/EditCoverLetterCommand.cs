using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.EditCoverLetter;

/// <summary>UC-062 R6 : retoucher le texte de la lettre, gratuitement, avec la version lue.</summary>
public sealed record EditCoverLetterCommand(Guid UserId, Guid TailoredCvId, int Version, string Body) : ICommand<EditCoverLetterResponse>;