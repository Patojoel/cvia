namespace CvIa.Application.Admin.Queries.SearchAccounts;

public interface ISearchAccountsReader
{
    /// <summary>Le compte qui répond au critère donné (un seul des trois), ou aucun.</summary>
    Task<IReadOnlyList<FoundAccountReadModel>> Find(Guid? userId, string? e164, string? verifiedEmail, CancellationToken cancellationToken);
}