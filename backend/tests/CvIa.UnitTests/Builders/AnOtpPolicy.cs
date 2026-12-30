using CvIa.Domain.Identity;

namespace CvIa.UnitTests.Builders;

internal static class AnOtpPolicy
{
    public static OtpPolicy Default(int dailyBudget = 2000) => new(
        CodeLifetime: TimeSpan.FromSeconds(300),
        ResendDelay: TimeSpan.FromSeconds(60),
        Window: TimeSpan.FromMinutes(60),
        MaxCodesPerNumber: 10,
        MaxCodesPerNumberAndDevice: 5,
        MaxCodesPerDevice: 10,
        MaxAttempts: 3,
        Lockout: TimeSpan.FromMinutes(15),
        VerificationReplay: TimeSpan.FromSeconds(60),
        DailyBudgetPerCountry: dailyBudget,
        MaxCodesPerNumberPerDay: 20);
}