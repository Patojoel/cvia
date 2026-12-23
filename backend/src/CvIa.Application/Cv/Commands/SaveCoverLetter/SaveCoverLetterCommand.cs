using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.SaveCoverLetter;

/// <summary>Le résultat de la tâche <c>cv.letter</c> : le texte de la lettre, vérifié.</summary>
public sealed record SaveCoverLetterCommand(Guid UserId, Guid TailoredCvId, Guid JobId, string Body) : ICommand<SaveCoverLetterResponse>;