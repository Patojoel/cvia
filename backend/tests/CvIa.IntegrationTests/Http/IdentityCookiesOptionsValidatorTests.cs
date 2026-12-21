using CvIa.Api.Identity.Cookies;

using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace CvIa.IntegrationTests.Http;

public sealed class IdentityCookiesOptionsValidatorTests
{
    [Theory]
    [InlineData("Development")]
    [InlineData("Test")]
    public void M6_non_secure_cookies_are_accepted_in_Development_and_Test_only(string environment)
    {
        Assert.True(Validate(secure: false, environment).Succeeded);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Preview")]
    public void M6_non_secure_cookies_are_refused_everywhere_else(string environment)
    {
        var result = Validate(secure: false, environment);

        Assert.True(result.Failed);
        Assert.Contains("Development", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void M6_secure_cookies_are_accepted_everywhere(string environment)
    {
        Assert.True(Validate(secure: true, environment).Succeeded);
    }

    private static Microsoft.Extensions.Options.ValidateOptionsResult Validate(bool secure, string environment) =>
        new IdentityCookiesOptionsValidator(new FakeEnvironment(environment)).Validate(name: null, new IdentityCookiesOptions { Secure = secure });

    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "CvIa.Tests";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}