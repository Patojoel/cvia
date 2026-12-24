namespace CvIa.Application.Identity.Queries.GetAccountAccess;

public interface IAccountAccessReader
{
    Task<AccountAccessReadModel> Read(Guid userId, CancellationToken cancellationToken);
}