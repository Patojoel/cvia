using CvIa.Application.JobAlerts.Ports;
using CvIa.Application.Shared;

namespace CvIa.Application.JobAlerts.Commands.KeepAlertSearch;

public sealed class KeepAlertSearchHandler(IAlertSearches searches) : ICommandHandler<KeepAlertSearchCommand, KeepAlertSearchResponse>
{
    public async Task<KeepAlertSearchResponse> Handle(KeepAlertSearchCommand command, CancellationToken cancellationToken)
    {
        await searches.Put(command.Search, cancellationToken);
        return new KeepAlertSearchResponse(command.Search.Postings.Count);
    }
}