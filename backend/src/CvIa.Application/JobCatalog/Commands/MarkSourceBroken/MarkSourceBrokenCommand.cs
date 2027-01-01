using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.MarkSourceBroken;

/// <summary>UC-120 R13.</summary>
public sealed record MarkSourceBrokenCommand(Guid SourceId, int FailedNights) : ICommand<MarkSourceBrokenResponse>;