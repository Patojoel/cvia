using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Commands.BackfillObtained;

public sealed class BackfillObtainedHandler(IObtainedHistory history, IObtainedPostingRepository obtained)
    : ICommandHandler<BackfillObtainedCommand, BackfillObtainedResponse>
{
    public const int Batch = 500;

    public async Task<BackfillObtainedResponse> Handle(BackfillObtainedCommand command, CancellationToken cancellationToken)
    {
        var offers = await history.Read(command.FromAlerts, command.After, Batch, cancellationToken);
        List<ObtainedPosting> found = [];
        List<ObtainedPosting> marks = [];
        var skipped = 0;
        foreach (var offer in offers)
        {
            var posting = offer.Posting;
            var country = offer.CountryCode.Length > 0 ? offer.CountryCode : Countries.OfLocation(posting.Location);
            if (country is null)
            {
                skipped++;
                continue;
            }

            found.Add(new ObtainedPosting(
                offer.UserId,
                PostingFingerprint.Of(country, posting.Title, posting.Company, posting.Location, posting.Text),
                offer.ObtainedAt));
            marks.AddRange(ObtainedPosting.MarksOf(offer.UserId, JobPostings.CopyMarks(posting, country), offer.ObtainedAt));
        }

        await obtained.AddMissing(marks, cancellationToken);

        return new BackfillObtainedResponse(
            offers.Count == Batch ? offers[^1].Id : null, await obtained.AddMissing(found, cancellationToken), skipped);
    }
}