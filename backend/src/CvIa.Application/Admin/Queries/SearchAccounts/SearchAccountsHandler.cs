using CvIa.Application.Identity.Queries.NormalizePhoneNumber;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Admin.Queries.SearchAccounts;

public sealed class SearchAccountsHandler(IQueryDispatcher queries, ISearchAccountsReader reader)
    : IQueryHandler<SearchAccountsQuery, AccountSearchReadModel>
{
    public async Task<AccountSearchReadModel> Handle(SearchAccountsQuery query, CancellationToken cancellationToken)
    {
        var e164 = query.PhoneNumber is null
            ? null
            : (await queries.Send(new NormalizePhoneNumberQuery(query.PhoneNumber, query.CountryCode), cancellationToken)).E164;
        var email = query.Email is null ? null : EmailAddress.Normalize(query.Email);
        return new AccountSearchReadModel(await reader.Find(query.UserId, e164, email, cancellationToken));
    }
}