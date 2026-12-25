using CvIa.Application.Shared;

namespace CvIa.Application.Referrals.Queries.GetMyReferral;

public sealed record GetMyReferralQuery(Guid UserId) : IQuery<MyReferralReadModel>;