namespace CvIa.Application.Identity.Queries.GetAccountAccess;

public interface IAccountAccessReader
{
    Task<bool> IsOpen(Guid userId, CancellationToken cancellationToken);
}