using CvIa.Application.JobCatalog;
using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.AssessCountry;

public sealed class AssessCountryHandler(CountryReadiness readiness)
    : ICommandHandler<AssessCountryCommand, AssessCountryResponse>
{
    public async Task<AssessCountryResponse> Handle(AssessCountryCommand command, CancellationToken cancellationToken)
    {
        return new AssessCountryResponse(
            await readiness.Assess(command.CountryCode, command.Today, exceptSourceId: null, cancellationToken));
    }
}