using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Commands.ForgetSearchReasons;

public sealed class ForgetSearchReasonsHandler(IJobSearchRepository searches) : ICommandHandler<ForgetSearchReasonsCommand, ForgetSearchReasonsResponse>
{
    public async Task<ForgetSearchReasonsResponse> Handle(ForgetSearchReasonsCommand command, CancellationToken cancellationToken)
    {
        await searches.ForgetReasons(command.UserId, cancellationToken);
        return new ForgetSearchReasonsResponse(command.UserId);
    }
}