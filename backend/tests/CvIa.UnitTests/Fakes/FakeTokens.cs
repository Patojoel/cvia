using CvIa.Application.Identity.Ports;

namespace CvIa.UnitTests.Fakes;

internal sealed class FakeAccessTokenIssuer : IAccessTokenIssuer
{
    public IssuedAccessToken Issue(Guid userId, DateTimeOffset now) => new($"access-{userId}", now.AddMinutes(15));
}

internal sealed class FakeRefreshTokenGenerator : IRefreshTokenGenerator
{
    private int _count;

    public NewRefreshToken New()
    {
        var value = $"refresh-{++_count}";
        return new NewRefreshToken(value, Hash(value));
    }

    public byte[] Hash(string value) => System.Text.Encoding.UTF8.GetBytes("hash:" + value);
}