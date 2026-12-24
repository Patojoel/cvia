using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.DeleteApplication;

/// <summary>UC-091 R5.</summary>
public sealed record DeleteApplicationCommand(Guid UserId, Guid ApplicationId) : ICommand<DeleteApplicationResponse>;

public sealed record DeleteApplicationResponse(Guid Id);