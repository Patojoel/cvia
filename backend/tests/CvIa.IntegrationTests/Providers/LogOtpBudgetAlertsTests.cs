using CvIa.Infrastructure.Identity.Providers;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Providers;

public sealed class LogOtpBudgetAlertsTests
{
    [Fact]
    public void UC111_R4_half_of_the_budget_is_a_warning_once_an_hour_and_does_not_silence_the_alarm()
    {
        using var logs = new CapturedLogs();
        using var factory = LoggerFactory.Create(logging => logging.AddProvider(logs));
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero));
        var alerts = new LogOtpBudgetAlerts(factory.CreateLogger<LogOtpBudgetAlerts>(), time);

        alerts.BudgetHalfUsed("CM");
        alerts.BudgetHalfUsed("CM");
        alerts.BudgetReached("CM");

        Assert.Equal([LogLevel.Warning, LogLevel.Error], logs.Entries.Select(entry => entry.Level));
    }

    [Fact]
    public void UC111_R4_ordinary_refusals_are_one_error_line_an_hour_per_country()
    {
        using var logs = new CapturedLogs();
        using var factory = LoggerFactory.Create(logging => logging.AddProvider(logs));
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero));
        var alerts = new LogOtpBudgetAlerts(factory.CreateLogger<LogOtpBudgetAlerts>(), time);

        alerts.OrdinaryRequestsRefused("CM");
        alerts.OrdinaryRequestsRefused("CM");
        alerts.BudgetReached("CM");
        time.Advance(TimeSpan.FromHours(1));
        alerts.OrdinaryRequestsRefused("CM");

        Assert.Equal([LogLevel.Error, LogLevel.Error, LogLevel.Error], logs.Entries.Select(entry => entry.Level));
        Assert.Contains("Country=CM", logs.Entries[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void UC111_R4_a_full_budget_is_logged_as_an_error_once_an_hour_at_most_and_per_country()
    {
        using var logs = new CapturedLogs();
        using var factory = LoggerFactory.Create(logging => logging.AddProvider(logs));
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 26, 10, 0, 0, TimeSpan.Zero));
        var alerts = new LogOtpBudgetAlerts(factory.CreateLogger<LogOtpBudgetAlerts>(), time);

        alerts.BudgetReached("CM");
        alerts.BudgetReached("CM");
        time.Advance(TimeSpan.FromMinutes(59));
        alerts.BudgetReached("CM");
        alerts.BudgetReached("CI");
        time.Advance(TimeSpan.FromMinutes(1));
        alerts.BudgetReached("CM");

        Assert.Equal([LogLevel.Error, LogLevel.Error, LogLevel.Error], logs.Entries.Select(entry => entry.Level));
        Assert.Equal(["CM", "CI", "CM"], logs.Entries.Select(entry => entry.Text.Contains("Country=CM", StringComparison.Ordinal) ? "CM" : "CI"));
    }
}