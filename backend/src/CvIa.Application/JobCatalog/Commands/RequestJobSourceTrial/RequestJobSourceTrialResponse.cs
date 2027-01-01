namespace CvIa.Application.JobCatalog.Commands.RequestJobSourceTrial;

/// <summary>La tâche de l'essai.</summary>
/// <param name="JobId">Son état se lit dans le dernier essai de la source.</param>
public sealed record RequestJobSourceTrialResponse(Guid JobId);