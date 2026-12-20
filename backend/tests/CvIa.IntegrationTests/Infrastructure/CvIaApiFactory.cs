using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>L'API complète en mémoire, branchée sur le PostgreSQL du conteneur, avec une clé JWT de test.</summary>
public sealed class CvIaApiFactory(string connectionString, string? jwtSigningKey = null) : WebApplicationFactory<Program>
{
    public const string AllowedOrigin = "http://localhost:5173";

    private const string Issuer = "cvia-tests";
    private const string Audience = "cvia-tests-clients";
    // 32 octets en base64 : clé de test uniquement.
    private const string SigningKey = "AQIDBAUGBwgJCgsMDQ4PEBESExQVFhcYGRobHB0eHyA=";

    public const string OtherSigningKey = "ICEiIyQlJicoKSorLC0uLzAxMjM0NTY3ODk6Ozw9Pj8=";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Test");
        builder.UseSetting("ConnectionStrings:CvIa", connectionString);
        builder.UseSetting("Jwt:Issuer", Issuer);
        builder.UseSetting("Jwt:Audience", Audience);
        builder.UseSetting("Jwt:SigningKey", jwtSigningKey ?? SigningKey);
        builder.UseSetting("Cors:AllowedOrigins:0", AllowedOrigin);
    }

    /// <summary>Un jeton valide pour cet utilisateur ; les paramètres servent à fabriquer un mauvais jeton.</summary>
    public static string CreateToken(Guid userId, TimeSpan? lifetime = null, string? signingKey = null, string tokenType = "at+jwt")
    {
        var now = DateTime.UtcNow;
        var expires = now + (lifetime ?? TimeSpan.FromMinutes(5));
        var descriptor = new SecurityTokenDescriptor
        {
            TokenType = tokenType,
            Issuer = Issuer,
            Audience = Audience,
            Claims = new Dictionary<string, object> { ["sub"] = userId.ToString() },
            NotBefore = expires < now ? expires.AddHours(-1) : now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Convert.FromBase64String(signingKey ?? SigningKey)),
                SecurityAlgorithms.HmacSha256),
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}