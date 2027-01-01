using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.SaveSourceList;

public sealed class SaveSourceListHandler(ISourceReadingRepository readings)
    : ICommandHandler<SaveSourceListCommand, SaveSourceListResponse>
{
    public async Task<SaveSourceListResponse> Handle(SaveSourceListCommand command, CancellationToken cancellationToken)
    {
        if (!await readings.HoldSource(command.SourceId, cancellationToken))
        {
            return new SaveSourceListResponse(0);
        }

        await readings.SaveList(command.SourceId, command.Night, command.Pages, cancellationToken);
        if (command.Listed is { } listed)
        {
            await readings.SetCount(command.ReadingId, ReadingCounts.Listed, listed, cancellationToken);
        }

        return new SaveSourceListResponse(command.Pages.Count);
    }
}