using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobCatalog.Commands.ReviewJobSourceTerms;

public sealed class ReviewJobSourceTermsHandler(IJobSourceRepository sources, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<ReviewJobSourceTermsCommand, ReviewJobSourceTermsResponse>
{
    public async Task<ReviewJobSourceTermsResponse> Handle(ReviewJobSourceTermsCommand command, CancellationToken cancellationToken)
    {
        var source = await sources.Get(command.SourceId, cancellationToken);
        // Sans nouvel essai : l'écran a lu un état qui n'est plus.
        if (source.Version != command.Version)
        {
            throw new ConcurrencyConflictError();
        }

        var isChanged = source.ReviewTerms(
            command.Verdict, command.Note, command.ReviewerName, command.ReviewedOn, ids.NewId(), command.AdminId, clock.GetUtcNow());
        if (isChanged)
        {
            await sources.Save(source, cancellationToken);
        }

        return new ReviewJobSourceTermsResponse(source.Id, isChanged);
    }
}