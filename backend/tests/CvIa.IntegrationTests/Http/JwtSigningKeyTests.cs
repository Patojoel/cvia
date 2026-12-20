using CvIa.IntegrationTests.Infrastructure;

namespace CvIa.IntegrationTests.Http;

public sealed class JwtSigningKeyTests(PostgresFixture postgres)
{
    [Theory]
    [InlineData("pas-du-base64 !!")]
    [InlineData("c2VjcmV0Y291cnQ=")] // base64 valide, mais 11 octets
    public void The_API_refuses_to_start_with_a_weak_or_malformed_signing_key(string key)
    {
        using var factory = new CvIaApiFactory(postgres.ConnectionString, key);

        var error = Record.Exception(() => factory.CreateClient());

        Assert.NotNull(error);
        Assert.Contains("Jwt:SigningKey", error.ToString(), StringComparison.Ordinal);
    }
}