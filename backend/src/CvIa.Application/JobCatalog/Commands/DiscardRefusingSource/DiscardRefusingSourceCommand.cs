using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.DiscardRefusingSource;

/// <summary>UC-120 R2 : le site refuse les robots. Un changement fait à l'écran au même moment est relu.</summary>
public sealed record DiscardRefusingSourceCommand(Guid SourceId, string Refusal)
    : ICommand<DiscardRefusingSourceResponse>, IRetriedOnConcurrencyConflict;