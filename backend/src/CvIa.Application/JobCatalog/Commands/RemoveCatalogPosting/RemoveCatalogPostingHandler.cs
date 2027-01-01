using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Commands.RemoveCatalogPosting;

public sealed class RemoveCatalogPostingHandler(IPublishedPostingRepository postings, TimeProvider clock)
    : ICommandHandler<RemoveCatalogPostingCommand, RemoveCatalogPostingResponse>
{
    public async Task<RemoveCatalogPostingResponse> Handle(RemoveCatalogPostingCommand command, CancellationToken cancellationToken)
    {
        var posting = await postings.Get(command.PostingId, cancellationToken);
        var at = clock.GetUtcNow();
        posting.Remove(command.Reason, command.AdminId, at);
        await postings.Remove(posting, at, cancellationToken);
        return new RemoveCatalogPostingResponse(posting.Id);
    }
}