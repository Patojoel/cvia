using CvIa.Api.Shared;

namespace CvIa.IntegrationTests.Http;

public sealed class CorsOriginRulesTests
{
    [Fact]
    public void Production_refuses_an_empty_list()
    {
        Assert.Throws<InvalidOperationException>(() => CorsExtensions.ValidateOrigins([], isProduction: true));
    }

    [Fact]
    public void Production_refuses_an_origin_that_is_not_https()
    {
        Assert.Throws<InvalidOperationException>(
            () => CorsExtensions.ValidateOrigins(["http://app.example.com"], isProduction: true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void No_environment_accepts_a_wildcard(bool isProduction)
    {
        Assert.Throws<InvalidOperationException>(() => CorsExtensions.ValidateOrigins(["*"], isProduction));
    }

    [Fact]
    public void Production_accepts_https_origins()
    {
        CorsExtensions.ValidateOrigins(["https://app.example.com"], isProduction: true);
    }

    [Fact]
    public void Development_accepts_an_http_localhost_origin_and_an_empty_list()
    {
        CorsExtensions.ValidateOrigins(["http://localhost:5173"], isProduction: false);
        CorsExtensions.ValidateOrigins([], isProduction: false);
    }
}