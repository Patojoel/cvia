using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.CompleteSourceReading;

public sealed record CompleteSourceReadingCommand(Guid ReadingId, Guid SourceId, DateOnly Night, string Outcome, string? Reason = null)
    : ICommand<CompleteSourceReadingResponse>;