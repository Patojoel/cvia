using CvIa.Api.Admin.Requests;
using CvIa.Application.Billing.Commands.AdjustCredits;
using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Api.Admin.Mappers;

internal static class AdjustCreditsMapper
{
    public static AdjustCreditsCommand ToCommand(Guid userId, string idempotencyKey, AdjustCreditsRequest body, ICurrentUser admin) =>
        new(admin.UserId, userId, idempotencyKey, body.Amount, CreditAdjustmentReasons.Parse(body.Reason), body.SourceId, body.Comment);
}