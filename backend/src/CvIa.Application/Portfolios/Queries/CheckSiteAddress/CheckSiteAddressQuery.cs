using CvIa.Application.Shared;

namespace CvIa.Application.Portfolios.Queries.CheckSiteAddress;

public sealed record CheckSiteAddressQuery(Guid UserId, string Address) : IQuery<SiteAddressReadModel>;

/// <summary>
/// UC-110 R3 : <see cref="Address"/> telle que demandée ; <see cref="Suggestion"/> : elle-même si elle est libre, sinon la suivante libre
/// (vide si rien d'exploitable).
/// </summary>
public sealed record SiteAddressReadModel(string Address, bool IsFree, string Suggestion);