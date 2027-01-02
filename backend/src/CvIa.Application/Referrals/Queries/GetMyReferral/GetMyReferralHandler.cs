using CvIa.Application.Shared;
using CvIa.Domain.Referrals;

namespace CvIa.Application.Referrals.Queries.GetMyReferral;

public sealed class GetMyReferralHandler(IMyReferralReader reader) : IQueryHandler<GetMyReferralQuery, MyReferralReadModel>
{
    private const int MaxReferred = 500;

    public async Task<MyReferralReadModel> Handle(GetMyReferralQuery query, CancellationToken cancellationToken)
    {
        var code = await reader.FindCode(query.UserId, cancellationToken);
        var totals = await reader.Totals(query.UserId, cancellationToken);
        var referred = await reader.Latest(query.UserId, MaxReferred, cancellationToken);
        return new MyReferralReadModel(code, ReferralRules.CreditsEach, totals.EarnedCredits, totals.ReferredCount, referred);
    }
}