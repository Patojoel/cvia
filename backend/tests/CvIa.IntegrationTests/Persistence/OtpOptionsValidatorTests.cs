using CvIa.Infrastructure.Identity.Options;

using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace CvIa.IntegrationTests.Persistence;

public sealed class OtpOptionsValidatorTests
{
    [Theory]
    [InlineData("Development")]
    [InlineData("Test")]
    public void The_SMTP_sender_is_accepted_in_Development_and_Test_only(string environment)
    {
        var result = Validate(new OtpOptions { Sender = "Smtp" }, environment);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Preview")]
    public void The_SMTP_sender_is_refused_outside_Development_and_Test_because_it_reaches_no_phone(string environment)
    {
        var result = Validate(new OtpOptions { Sender = "Smtp" }, environment);

        Assert.True(result.Failed);
        Assert.Contains("Development", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void M2_the_lock_must_outlast_the_code_because_it_is_counted_from_the_last_rejection()
    {
        var result = Validate(new OtpOptions { Sender = "Smtp", CodeLifetimeSeconds = 900, LockoutMinutes = 15 }, "Development");

        Assert.True(result.Failed);
        Assert.Contains("LockoutMinutes", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void M2_a_lock_one_second_longer_than_the_code_is_accepted()
    {
        var result = Validate(new OtpOptions { Sender = "Smtp", CodeLifetimeSeconds = 899, LockoutMinutes = 15 }, "Development");

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void I2_the_per_device_ceiling_of_a_number_cannot_exceed_its_global_ceiling()
    {
        var result = Validate(new OtpOptions { Sender = "Smtp", MaxCodesPerNumber = 4, MaxCodesPerNumberAndDevice = 5 }, "Development");

        Assert.True(result.Failed);
        Assert.Contains("MaxCodesPerNumberAndDevice", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Test")]
    [InlineData("Staging")]
    [InlineData("Production")]
    public void UC111_R6_WhatsApp_with_its_settings_is_accepted_everywhere(string environment)
    {
        var result = Validate(new OtpOptions { Sender = "WhatsApp", WhatsApp = Settings(), DailyBudgetPerCountry = 200 }, environment);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(nameof(WhatsAppOtpOptions.PhoneNumberId), "")]
    [InlineData(nameof(WhatsAppOtpOptions.PhoneNumberId), "+237612345678")]
    [InlineData(nameof(WhatsAppOtpOptions.PhoneNumberId), "12/../34")]
    [InlineData(nameof(WhatsAppOtpOptions.AccessToken), "")]
    [InlineData(nameof(WhatsAppOtpOptions.AccessToken), "EAAG secret")]
    [InlineData(nameof(WhatsAppOtpOptions.AccessToken), "EAAGsecret\n")]
    [InlineData(nameof(WhatsAppOtpOptions.AccessToken), "EAAGsecret\u00e9")]
    [InlineData(nameof(WhatsAppOtpOptions.ApiVersion), "")]
    [InlineData(nameof(WhatsAppOtpOptions.ApiVersion), "23.0")]
    [InlineData(nameof(WhatsAppOtpOptions.ApiVersion), "v23")]
    [InlineData(nameof(WhatsAppOtpOptions.ApiVersion), "v23.0/../..")]
    [InlineData(nameof(WhatsAppOtpOptions.TemplateName), " ")]
    [InlineData(nameof(WhatsAppOtpOptions.LanguageFr), "")]
    [InlineData(nameof(WhatsAppOtpOptions.LanguageEn), "")]
    public void UC111_R6_a_missing_or_malformed_WhatsApp_setting_stops_the_start_without_quoting_the_token(string setting, string value)
    {
        var settings = Settings();
        typeof(WhatsAppOtpOptions).GetProperty(setting)!.SetValue(settings, value);

        var result = Validate(new OtpOptions { Sender = "WhatsApp", WhatsApp = settings, DailyBudgetPerCountry = 200 }, "Production");

        Assert.True(result.Failed);
        Assert.Contains($"Identity:Otp:WhatsApp:{setting}", result.FailureMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("EAAG", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void UC111_R4_the_daily_budget_must_be_chosen_when_WhatsApp_sends_because_no_default_fits_a_new_account()
    {
        var result = Validate(new OtpOptions { Sender = "WhatsApp", WhatsApp = Settings() }, "Production");

        Assert.True(result.Failed);
        Assert.Contains("Identity:Otp:DailyBudgetPerCountry", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Staging")]
    [InlineData("Production")]
    public void UC111_R9_sign_in_by_number_can_be_closed_on_purpose_and_then_asks_for_no_WhatsApp_setting(string environment)
    {
        var result = Validate(new OtpOptions { Sender = "Closed" }, environment);

        Assert.True(result.Succeeded);
    }

    private static WhatsAppOtpOptions Settings() =>
        new() { PhoneNumberId = "104567890123456", AccessToken = "EAAGsecret", ApiVersion = "v23.0", TemplateName = "code_cvia" };

    [Theory]
    [InlineData("")]
    [InlineData("Twilio")]
    public void An_unknown_sender_is_refused(string sender)
    {
        var result = Validate(new OtpOptions { Sender = sender }, "Development");

        Assert.True(result.Failed);
    }

    private static Microsoft.Extensions.Options.ValidateOptionsResult Validate(OtpOptions options, string environment) =>
        new OtpOptionsValidator(new FakeEnvironment(environment)).Validate(name: null, options);

    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "CvIa.Tests";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}