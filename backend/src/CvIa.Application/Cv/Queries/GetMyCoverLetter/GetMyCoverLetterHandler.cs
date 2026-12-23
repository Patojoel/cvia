using CvIa.Application.Cv.Queries.GetMyTailoredCv;
using CvIa.Application.Shared;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Queries.GetMyCoverLetter;

public sealed class GetMyCoverLetterHandler(IMyCoverLetterReader reader) : IQueryHandler<GetMyCoverLetterQuery, CoverLetterReadModel>
{
    public async Task<CoverLetterReadModel> Handle(GetMyCoverLetterQuery query, CancellationToken cancellationToken)
    {
        var row = await reader.Find(query.UserId, query.TailoredCvId, cancellationToken) ?? throw new CoverLetterNotFound();
        var failed = row.Outcome == GetMyTailoredCvHandler.Failed;
        var status = row.Outcome is null ? "writing" : row.Body is not null ? "ready" : "failed";
        return new CoverLetterReadModel(
            row.TailoredCvId, status, failed ? row.ErrorCode : null, row.Tone, row.Language, row.Body, row.Version, row.UpdatedAt);
    }
}