using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.MergeTranslation;

public sealed class MergeTranslationHandler(ICatalogUpkeep upkeep)
    : ICommandHandler<MergeTranslationCommand, MergeTranslationResponse>
{
    public async Task<MergeTranslationResponse> Handle(MergeTranslationCommand command, CancellationToken cancellationToken)
    {
        return new MergeTranslationResponse(
            await upkeep.Merge(command.KeptId, command.OtherId, command.Night, cancellationToken));
    }
}