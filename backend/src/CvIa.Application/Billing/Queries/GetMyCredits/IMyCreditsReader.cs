namespace CvIa.Application.Billing.Queries.GetMyCredits;

public interface IMyCreditsReader
{
    Task<MyCreditsReadModel> Read(Guid userId, int maxEntries, CancellationToken cancellationToken);
}