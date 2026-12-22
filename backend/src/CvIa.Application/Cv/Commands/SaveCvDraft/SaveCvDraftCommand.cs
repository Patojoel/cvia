using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveCvDraft;

/// <summary>UC-031 R2 : garde les réponses du parcours guidé et la question atteinte.</summary>
public sealed record SaveCvDraftCommand(Guid UserId, CvDocument Document, string Step) : ICommand<SaveCvDraftResponse>;