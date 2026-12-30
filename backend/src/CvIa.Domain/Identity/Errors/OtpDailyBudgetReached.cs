using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

public sealed class OtpDailyBudgetReached(int retryAfterSeconds)
    : TooManyRequestsError("OTP_DAILY_BUDGET_REACHED", "Trop de codes demandés pour le moment. Réessaie plus tard.", retryAfterSeconds);