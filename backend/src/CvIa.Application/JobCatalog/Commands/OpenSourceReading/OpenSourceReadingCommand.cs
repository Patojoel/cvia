using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.OpenSourceReading;

public sealed record OpenSourceReadingCommand(Guid SourceId, DateOnly Night) : ICommand<OpenSourceReadingResponse>;