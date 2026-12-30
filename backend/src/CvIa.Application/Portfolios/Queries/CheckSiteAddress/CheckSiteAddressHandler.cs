using CvIa.Application.Shared;
using CvIa.Domain.Portfolios;

namespace CvIa.Application.Portfolios.Queries.CheckSiteAddress;

public sealed class CheckSiteAddressHandler(ISiteAddressReader addresses) : IQueryHandler<CheckSiteAddressQuery, SiteAddressReadModel>
{
    public async Task<SiteAddressReadModel> Handle(CheckSiteAddressQuery query, CancellationToken cancellationToken)
    {
        var wanted = SiteAddress.IsWellFormed(query.Address) ? query.Address : SiteAddress.Propose(query.Address);
        var suggestion = await addresses.FirstFree(query.UserId, wanted, cancellationToken);
        return new SiteAddressReadModel(query.Address, suggestion == query.Address, suggestion);
    }
}