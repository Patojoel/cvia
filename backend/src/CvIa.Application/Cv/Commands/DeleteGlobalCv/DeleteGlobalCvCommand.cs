using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.DeleteGlobalCv;

/// <summary>UC-037 : supprime le CV global du compte et sa photo ; son identité est gardée.</summary>
public sealed record DeleteGlobalCvCommand(Guid UserId) : ICommand<DeleteGlobalCvResponse>;