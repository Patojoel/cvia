using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.ReopenJobSource;

/// <summary>UC-119 R7 : remettre à contrôler, avec l'accord écrit du site.</summary>
public sealed record ReopenJobSourceCommand(Guid AdminId, Guid SourceId, string WrittenAgreement)
    : ICommand<ReopenJobSourceResponse>, IRetriedOnConcurrencyConflict;