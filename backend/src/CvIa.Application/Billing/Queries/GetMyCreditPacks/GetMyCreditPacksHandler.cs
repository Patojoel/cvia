using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Queries.GetMyCreditPacks;

/// <summary>
/// Le pays est celui du compte (R1), lu par la query d'<c>Identity</c> : <c>Billing</c> ne lit pas la table des utilisateurs.
/// </summary>
public sealed class GetMyCreditPacksHandler(IQueryDispatcher queries, ICreditPacksReader reader)
    : IQueryHandler<GetMyCreditPacksQuery, CreditPacksReadModel>
{
    public async Task<CreditPacksReadModel> Handle(GetMyCreditPacksQuery query, CancellationToken cancellationToken)
    {
        var me = await queries.Send(new GetMeQuery(query.UserId), cancellationToken);
        return await reader.ForCountry(me.CountryCode, me.UiLanguage, cancellationToken);
    }
}