using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.OpenSourceReading;

public sealed class OpenSourceReadingHandler(ISourceReadingRepository readings, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<OpenSourceReadingCommand, OpenSourceReadingResponse>
{
    public async Task<OpenSourceReadingResponse> Handle(OpenSourceReadingCommand command, CancellationToken cancellationToken)
    {
        var reading = await readings.Open(ids.NewId(), command.SourceId, command.Night, clock.GetUtcNow(), cancellationToken);
        return new OpenSourceReadingResponse(reading.Id, reading.IsListed, reading.IsCompleted);
    }
}