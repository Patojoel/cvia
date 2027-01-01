using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.CompleteSourceReading;

public sealed class CompleteSourceReadingHandler(ISourceReadingRepository readings, INightWork work, TimeProvider clock)
    : ICommandHandler<CompleteSourceReadingCommand, CompleteSourceReadingResponse>
{
    public async Task<CompleteSourceReadingResponse> Handle(
        CompleteSourceReadingCommand command, CancellationToken cancellationToken)
    {
        // Ce qui n'a pas été lu cette nuit (plafond, IA absente, coupure) attend : compté une fois, à la fin.
        var waiting = await work.CountPendingPages(command.SourceId, command.Night, cancellationToken);
        if (waiting > 0)
        {
            await readings.SetCount(command.ReadingId, ReadingCounts.Waiting, waiting, cancellationToken);
        }

        await readings.Complete(command.ReadingId, command.Outcome, command.Reason, clock.GetUtcNow(), cancellationToken);
        return new CompleteSourceReadingResponse(waiting);
    }
}