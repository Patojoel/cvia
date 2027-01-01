namespace CvIa.Application.JobCatalog.Commands.OpenSourceReading;

public sealed record OpenSourceReadingResponse(Guid ReadingId, bool IsListed, bool IsCompleted);