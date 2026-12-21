using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Queries.GetMyPaymentMethods;

/// <summary>UC-023 R4 : les moyens du pays du compte, lu par la query d'<c>Identity</c>.</summary>
public sealed class GetMyPaymentMethodsHandler(IQueryDispatcher queries, IPaymentMethodsReader reader)
    : IQueryHandler<GetMyPaymentMethodsQuery, PaymentMethodsReadModel>
{
    public async Task<PaymentMethodsReadModel> Handle(GetMyPaymentMethodsQuery query, CancellationToken cancellationToken)
    {
        var me = await queries.Send(new GetMeQuery(query.UserId), cancellationToken);
        return await reader.ForCountry(me.CountryCode, cancellationToken);
    }
}