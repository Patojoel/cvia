using CvIa.Api.Admin.Requests;
using CvIa.Application.Admin.Queries.SearchAccounts;

namespace CvIa.Api.Admin.Mappers;

internal static class SearchAccountsMapper
{
    public static SearchAccountsQuery ToQuery(SearchAccountsRequest body) =>
        new(body.UserId, body.PhoneNumber, body.CountryCode, body.Email);
}