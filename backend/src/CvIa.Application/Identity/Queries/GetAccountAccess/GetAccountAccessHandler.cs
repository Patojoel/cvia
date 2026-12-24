using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Queries.GetAccountAccess;

public sealed class GetAccountAccessHandler(IAccountAccessReader reader) : IQueryHandler<GetAccountAccessQuery, AccountAccessReadModel>
{
    public Task<AccountAccessReadModel> Handle(GetAccountAccessQuery query, CancellationToken cancellationToken) =>
        reader.Read(query.UserId, cancellationToken);
}