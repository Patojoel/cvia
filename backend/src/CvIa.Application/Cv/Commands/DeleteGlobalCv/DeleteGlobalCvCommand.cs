using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.DeleteGlobalCv;

/// <summary>UC-037 : supprime le CV global du compte, sa photo et son brouillon.</summary>
public sealed record DeleteGlobalCvCommand(Guid UserId) : ICommand<DeleteGlobalCvResponse>;