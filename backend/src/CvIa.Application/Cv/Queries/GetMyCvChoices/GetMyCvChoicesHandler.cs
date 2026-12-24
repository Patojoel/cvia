using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyCvChoices;

/// <summary>Le pays est celui du compte (R7), lu par la query d'<c>Identity</c> : <c>Cv</c> ne lit pas la table des utilisateurs.</summary>
public sealed class GetMyCvChoicesHandler(IQueryDispatcher queries, ICvChoicesReader reader) : IQueryHandler<GetMyCvChoicesQuery, CvChoicesReadModel>
{
    public async Task<CvChoicesReadModel> Handle(GetMyCvChoicesQuery query, CancellationToken cancellationToken)
    {
        var me = await queries.Send(new GetMeQuery(query.UserId), cancellationToken);
        return await reader.ForCountry(me.CountryCode, query.Language, cancellationToken);
    }
}