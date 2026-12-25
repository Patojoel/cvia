using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveOfferGrid;

public sealed class SaveOfferGridHandler(IOfferGridRepository grids, TimeProvider clock) : ICommandHandler<SaveOfferGridCommand, SaveOfferGridResponse>
{
    public async Task<SaveOfferGridResponse> Handle(SaveOfferGridCommand command, CancellationToken cancellationToken)
    {
        await grids.Save(command.UserId, command.OfferId, command.Grid, clock.GetUtcNow(), cancellationToken);
        return new SaveOfferGridResponse(command.OfferId);
    }
}