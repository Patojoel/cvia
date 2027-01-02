using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Queries.GetMyCredits;

/// <summary>UC-021 : le solde et l'historique, et ce qui attend un compte encore sans numéro (R12).</summary>
public sealed class GetMyCreditsHandler(IQueryDispatcher queries, IMyCreditsReader reader, IWelcomeBonusSettings welcomeBonus)
    : IQueryHandler<GetMyCreditsQuery, MyCreditsReadModel>
{
    /// <summary>De quoi suivre les crédits offerts ; l'historique complet se lit page par page (<c>ListMyCreditEntries</c>).</summary>
    public const int MaxEntries = 50;

    public async Task<MyCreditsReadModel> Handle(GetMyCreditsQuery query, CancellationToken cancellationToken)
    {
        var credits = await reader.Read(query.UserId, MaxEntries, cancellationToken);
        var me = await queries.Send(new GetMeQuery(query.UserId), cancellationToken);
        return me.PhoneNumber is not null
            ? credits
            : credits with { PendingWelcomeBonus = await welcomeBonus.CreditsFor(me.CountryCode, cancellationToken) };
    }
}