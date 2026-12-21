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
    public void The_SMTP_sender_is_refused_outside_Development_and_Test_because_no_real_SMS_provider_exists(string environment)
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