using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Commands.RecordApplicationStep;

/// <summary>UC-091 R2 : noter une étape (<c>waiting</c>, <c>interview</c> avec sa date, <c>refused</c>, <c>accepted</c>). L'id vient du front.</summary>
public sealed record RecordApplicationStepCommand(Guid UserId, Guid ApplicationId, Guid StepId, string Step, DateTimeOffset? OccursAt)
    : ICommand<ApplicationChangedResponse>;