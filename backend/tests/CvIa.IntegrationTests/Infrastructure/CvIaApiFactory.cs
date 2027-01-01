using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>L'API complète en mémoire, branchée sur le PostgreSQL du conteneur, avec une clé JWT de test.</summary>
public sealed class CvIaApiFactory(
    string connectionString,
    string? jwtSigningKey = null,
    Action<IServiceCollection>? configureServices = null,
    IReadOnlyDictionary<string, string>? settings = null) : WebApplicationFactory<Program>
{
    public const string AllowedOrigin = "http://localhost:5173";
    public const string TermsVersion = "2026-12-20";
    public const string FrontendBaseUrl = "http://localhost:5173";
    public const string GoogleRedirectUri = "http://localhost:5173/api/v1/auth/google/callback";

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
        builder.UseSetting("Identity:Otp:Sender", "Smtp");
        builder.UseSetting("Smtp:Host", "localhost");
        builder.UseSetting("Smtp:Port", "1026");
        builder.UseSetting("Smtp:From", "CV IA <no-reply@cvia.local>");
        builder.UseSetting("Identity:Consent:TermsVersion", TermsVersion);
        builder.UseSetting("Frontend:BaseUrl", FrontendBaseUrl);
        builder.UseSetting("Google:RedirectUri", GoogleRedirectUri);
        builder.UseSetting("Ai:EnableScriptedAssistant", "true");
        // 32 octets en base64 : clé de test uniquement.
        builder.UseSetting("Identity:Secrets:HashingKey", "QUJDREVGR0hJSktMTU5PUFFSU1RVVldYWVowMTIzNDU=");
        foreach (var (key, value) in settings ?? new Dictionary<string, string>())
        {
            builder.UseSetting(key, value);
        }

        // Les tests lancent les tâches IA eux-mêmes (AiJobRunner.RunOnce) : le worker en boucle
        // leur ferait concurrence et garderait des connexions dans chaque hôte de test.
        builder.ConfigureTestServices(services =>
        {
            var worker = services.Single(d => d.ImplementationType?.Name == "AiJobWorker");
            services.Remove(worker);
            // De même pour la nuit : lancés entre 0 h et 5 h, les tests liraient les sources d'eux-mêmes.
            services.Remove(services.Single(d => d.ImplementationType?.Name == "NightPass"));
        });

        if (configureServices is not null)
        {
            builder.ConfigureTestServices(configureServices);
        }
    }

    /// <summary>Un jeton valide pour cet utilisateur ; les paramètres servent à fabriquer un mauvais jeton.</summary>
    public static string CreateToken(
        Guid userId, TimeSpan? lifetime = null, string? signingKey = null, string tokenType = "at+jwt", DateTimeOffset? now = null,
        IReadOnlyDictionary<string, object>? extraClaims = null)
    {
        // Les tests à horloge factice passent son heure : l'API valide la durée du jeton avec cette horloge.
        var issuedAt = (now ?? DateTimeOffset.UtcNow).UtcDateTime;
        var expires = issuedAt + (lifetime ?? TimeSpan.FromMinutes(5));
        var descriptor = new SecurityTokenDescriptor
        {
            TokenType = tokenType,
            Issuer = Issuer,
            Audience = Audience,
            Claims = new Dictionary<string, object>(extraClaims ?? new Dictionary<string, object>()) { ["sub"] = userId.ToString() },
            NotBefore = expires < issuedAt ? expires.AddHours(-1) : issuedAt,
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Convert.FromBase64String(signingKey ?? SigningKey)),
                SecurityAlgorithms.HmacSha256),
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}