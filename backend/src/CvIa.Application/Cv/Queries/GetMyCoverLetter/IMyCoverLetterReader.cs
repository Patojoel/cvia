namespace CvIa.Application.Cv.Queries.GetMyCoverLetter;

public interface IMyCoverLetterReader
{
    Task<CoverLetterRow?> Find(Guid userId, Guid tailoredCvId, CancellationToken cancellationToken);
}