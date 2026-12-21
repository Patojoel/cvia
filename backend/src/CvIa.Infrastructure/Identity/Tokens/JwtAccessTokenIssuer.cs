using CvIa.Application.Identity.Ports;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CvIa.Infrastructure.Identity.Tokens;

/// <summary>JWT d'accès HS256 : <c>sub</c>, <c>iat</c>, <c>exp</c>, <c>iss</c>, <c>aud</c>, <c>typ=at+jwt</c>. Rien d'autre : ni numéro ni rôle.</summary>
internal sealed class JwtAccessTokenIssuer : IAccessTokenIssuer
{
    private readonly JwtOptions _options;
    private readonly SigningCredentials _credentials;
    private readonly JsonWebTokenHandler _handler = new() { SetDefaultTimesOnTokenCreation = false };

    public JwtAccessTokenIssuer(IOptions<JwtOptions> options)
    {
        _options = options.Value;
        var key = _options.DecodeSigningKey() ?? throw new InvalidOperationException("Jwt:SigningKey invalide.");
        _credentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256);
    }

    public IssuedAccessToken Issue(Guid userId, DateTimeOffset now)
    {
        var expiresAt = now.AddMinutes(_options.AccessTokenMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            TokenType = "at+jwt",
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Claims = new Dictionary<string, object> { ["sub"] = userId.ToString() },
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _credentials,
        };
        return new IssuedAccessToken(_handler.CreateToken(descriptor), expiresAt);
    }
}