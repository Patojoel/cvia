using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Identity.Options;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

using Polly;

namespace CvIa.Infrastructure.Identity.Providers;

/// <summary>
/// Le vrai Google : échange du code (avec le secret PKCE) puis validation de l'<c>id_token</c> par les clés publiques de Google
/// (signature, émetteur, audience, échéance). Toute panne ou tout refus devient <see cref="GoogleSignInUnavailable"/> : rien n'est créé.
/// </summary>
internal sealed partial class GoogleOAuthIdentityProvider(
    HttpClient http,
    IConfigurationManager<OpenIdConnectConfiguration> keys,
    IOptions<GoogleOptions> options,
    TimeProvider clock,
    ILogger<GoogleOAuthIdentityProvider> logger) : IGoogleIdentityProvider
{
    public const string AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
    public const string TokenEndpoint = "https://oauth2.googleapis.com/token";
    public const string DiscoveryEndpoint = "https://accounts.google.com/.well-known/openid-configuration";

    private static readonly string[] Issuers = ["https://accounts.google.com", "accounts.google.com"];
    private readonly JsonWebTokenHandler _handler = new();

    public Uri AuthorizationUrl(string state, string codeChallenge)
    {
        var google = options.Value;
        var query = new (string Name, string Value)[]
        {
            ("client_id", google.ClientId ?? ""),
            ("redirect_uri", google.RedirectUri),
            ("response_type", "code"),
            ("scope", "openid email"),
            ("state", state),
            ("code_challenge", codeChallenge),
            ("code_challenge_method", "S256"),
            ("prompt", "select_account"),
        };
        return new Uri($"{AuthorizationEndpoint}?{string.Join('&', query.Select(p => $"{p.Name}={Uri.EscapeDataString(p.Value)}"))}");
    }

    public async Task<GoogleIdentity> ExchangeCode(string authorizationCode, string codeVerifier, CancellationToken cancellationToken)
    {
        try
        {
            var idToken = await RequestIdToken(authorizationCode, codeVerifier, cancellationToken);
            return await Validate(idToken, cancellationToken);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested
            && error is HttpRequestException or JsonException or InvalidOperationException or IOException or ExecutionRejectedException
                or TaskCanceledException)
        {
            LogFailed(logger, error.GetType().Name);
            throw new GoogleSignInUnavailable();
        }
    }

    private async Task<string> RequestIdToken(string authorizationCode, string codeVerifier, CancellationToken cancellationToken)
    {
        var google = options.Value;
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"] = authorizationCode,
            ["client_id"] = google.ClientId ?? "",
            ["client_secret"] = google.ClientSecret ?? "",
            ["redirect_uri"] = google.RedirectUri,
            ["grant_type"] = "authorization_code",
            ["code_verifier"] = codeVerifier,
        });
        using var response = await http.PostAsync(TokenEndpoint, form, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            LogRefused(logger, (int)response.StatusCode);
            throw new GoogleSignInUnavailable();
        }

        var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
        return string.IsNullOrEmpty(token?.IdToken) ? throw new GoogleSignInUnavailable() : token.IdToken;
    }

    private async Task<GoogleIdentity> Validate(string idToken, CancellationToken cancellationToken)
    {
        var configuration = await keys.GetConfigurationAsync(cancellationToken);
        var result = await _handler.ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidIssuers = Issuers,
            ValidAudience = options.Value.ClientId,
            IssuerSigningKeys = configuration.SigningKeys,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            LifetimeValidator = (notBefore, expires, _, parameters) =>
            {
                var now = clock.GetUtcNow().UtcDateTime;
                return expires is not null
                    && expires.Value >= now - parameters.ClockSkew
                    && (notBefore is null || notBefore.Value <= now + parameters.ClockSkew);
            },
        });
        if (!result.IsValid)
        {
            LogInvalidToken(logger, result.Exception?.GetType().Name ?? "inconnue");
            throw new GoogleSignInUnavailable();
        }

        var subject = Claim(result, "sub");
        var email = Claim(result, "email");
        if (string.IsNullOrEmpty(subject) || string.IsNullOrEmpty(email))
        {
            throw new GoogleSignInUnavailable();
        }

        var verified = result.Claims.TryGetValue("email_verified", out var flag)
            && (flag is true || string.Equals(flag as string, "true", StringComparison.OrdinalIgnoreCase));
        return new GoogleIdentity(subject, email, verified);
    }

    private static string? Claim(TokenValidationResult result, string name) =>
        result.Claims.TryGetValue(name, out var value) ? value as string : null;

    [LoggerMessage(Level = LogLevel.Warning, Message = "Échange du code Google en échec ({ErrorType})")]
    private static partial void LogFailed(ILogger logger, string errorType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Google a refusé l'échange du code (HTTP {StatusCode})")]
    private static partial void LogRefused(ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "id_token Google refusé ({ErrorType})")]
    private static partial void LogInvalidToken(ILogger logger, string errorType);

    private sealed record TokenResponse([property: JsonPropertyName("id_token")] string? IdToken);
}