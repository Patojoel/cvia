using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SaveJobSourceTrial;

/// <summary>Garder ce qu'un essai a donné et terminer sa tâche.</summary>
public sealed record SaveJobSourceTrialCommand(Guid AdminId, Guid JobId, Guid SourceId, int Revision, TrialReport Report)
    : ICommand<SaveJobSourceTrialResponse>, IRetriedOnConcurrencyConflict;