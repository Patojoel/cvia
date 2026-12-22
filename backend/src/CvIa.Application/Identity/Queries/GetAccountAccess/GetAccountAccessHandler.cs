using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Queries.GetAccountAccess;

public sealed class GetAccountAccessHandler(IAccountAccessReader reader) : IQueryHandler<GetAccountAccessQuery, AccountAccessReadModel>
{
    public async Task<AccountAccessReadModel> Handle(GetAccountAccessQuery query, CancellationToken cancellationToken) =>
        new(await reader.IsOpen(query.UserId, cancellationToken));
}