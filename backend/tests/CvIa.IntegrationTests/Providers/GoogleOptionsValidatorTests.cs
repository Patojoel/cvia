using CvIa.Infrastructure.Identity.Options;

using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CvIa.IntegrationTests.Providers;

public sealed class GoogleOptionsValidatorTests
{
    private const string Redirect = "http://localhost:5173/api/v1/auth/google/callback";

    [Theory]
    [InlineData("Development")]
    [InlineData("Test")]
    public void Without_credentials_the_fake_is_accepted_in_Development_and_Test(string environment)
    {
        Assert.True(Validate(new GoogleOptions { RedirectUri = Redirect }, environment).Succeeded);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Without_credentials_startup_is_refused_elsewhere(string environment)
    {
        var result = Validate(new GoogleOptions { RedirectUri = "https://app.example/cb" }, environment);

        Assert.True(result.Failed);
        Assert.Contains("ClientId", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("id", null)]
    [InlineData(null, "secret")]
    [InlineData("id", " ")]
    public void A_half_configured_pair_counts_as_no_credentials(string? id, string? secret)
    {
        Assert.True(Validate(new GoogleOptions { ClientId = id, ClientSecret = secret, RedirectUri = "https://app.example/cb" }, "Production").Failed);
    }

    [Fact]
    public void With_credentials_production_starts_with_an_https_redirect()
    {
        var options = new GoogleOptions { ClientId = "id", ClientSecret = "secret", RedirectUri = "https://app.example/api/v1/auth/google/callback" };

        Assert.True(Validate(options, "Production").Succeeded);
    }

    [Fact]
    public void A_redirect_in_plain_http_is_refused_in_Production()
    {
        var result = Validate(new GoogleOptions { ClientId = "id", ClientSecret = "secret", RedirectUri = Redirect }, "Production");

        Assert.True(result.Failed);
        Assert.Contains("https", result.FailureMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/relative/path")]
    [InlineData("ftp://host/cb")]
    public void A_redirect_that_is_not_an_absolute_http_address_is_refused(string redirect)
    {
        Assert.True(Validate(new GoogleOptions { RedirectUri = redirect }, "Development").Failed);
    }

    private static ValidateOptionsResult Validate(GoogleOptions options, string environment) =>
        new GoogleOptionsValidator(new FakeEnvironment(environment)).Validate(name: null, options);

    private sealed class FakeEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "CvIa.Tests";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}