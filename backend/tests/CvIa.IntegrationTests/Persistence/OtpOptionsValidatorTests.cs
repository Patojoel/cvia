using CvIa.Infrastructure.Identity.Options;

using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace CvIa.IntegrationTests.Persistence;

public sealed class OtpOptionsValidatorTests
{
    [Theory]
    [InlineData("Development")]
    [InlineData("Test")]
    [InlineData("Staging")]
    public void The_SMTP_sender_is_accepted_outside_Production(string environment)
    {
        var result = Validate(new OtpOptions { Sender = "Smtp" }, environment);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void The_SMTP_sender_is_refused_in_Production_because_no_real_SMS_provider_exists()
    {
        var result = Validate(new OtpOptions { Sender = "Smtp" }, Environments.Production);

        Assert.True(result.Failed);
        Assert.Contains("Production", result.FailureMessage, StringComparison.Ordinal);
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