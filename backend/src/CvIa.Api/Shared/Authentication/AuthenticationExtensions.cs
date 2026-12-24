using System.Security.Claims;

using CvIa.Application.Identity.Queries.GetAccountAccess;
using CvIa.Application.Shared;
using CvIa.Infrastructure.Identity.Tokens;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CvIa.Api.Shared.Authentication;

internal static class AuthenticationExtensions
{
    /// <summary>Authentification par jeton JWT, et politique de repli : toute route exige un utilisateur connecté.</summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                jwt => jwt.DecodeSigningKey() is not null,
                $"Jwt:SigningKey doit être une chaîne base64 qui décode au moins {JwtOptions.MinSigningKeyBytes} octets (openssl rand -base64 32).")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>, TimeProvider>((bearer, jwt, time) =>
            {
                // Sans cela, le claim "sub" serait renommé et HttpCurrentUser ne le trouverait pas.
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Value.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Value.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        jwt.Value.DecodeSigningKey() ?? throw new InvalidOperationException("Jwt:SigningKey invalide.")),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidTypes = ["at+jwt"],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    // L'horloge du projet (TimeProvider) décide de l'expiration, comme pour l'émission du jeton.
                    LifetimeValidator = (notBefore, expires, _, parameters) =>
                    {
                        var now = time.GetUtcNow().UtcDateTime;
                        return expires is not null
                            && expires.Value >= now - parameters.ClockSkew
                            && (notBefore is null || notBefore.Value <= now + parameters.ClockSkew);
                    },
                };
                // L'en-tête reste possible (tests, fichier .http) ; sinon le navigateur envoie le cookie HttpOnly.
                bearer.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (string.IsNullOrEmpty(context.Request.Headers.Authorization)
                            && context.Request.Cookies.TryGetValue(SessionCookieNames.AccessToken, out var token))
                        {
                            context.Token = token;
                        }

                        return Task.CompletedTask;
                    },
                    // UC-010 R4 : un compte supprimé ou effacé ne sert plus, même avec un jeton encore valide.
                    // UC-072 RC2 : le rôle admin est relu à chaque requête ; un claim reçu dans le jeton est d'abord retiré.
                    OnTokenValidated = async context =>
                    {
                        if (!Guid.TryParse(context.Principal?.FindFirst("sub")?.Value, out var userId))
                        {
                            context.Fail("Jeton sans compte.");
                            return;
                        }

                        var access = await context.HttpContext.RequestServices.GetRequiredService<IQueryDispatcher>()
                            .Send(new GetAccountAccessQuery(userId), context.HttpContext.RequestAborted);
                        if (!access.IsOpen)
                        {
                            context.Fail("Compte fermé.");
                            return;
                        }

                        ApplyAdminRole(context.Principal!, access.IsAdmin);
                    },
                };
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(AdminAccess.PolicyName, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(AdminAccess.ClaimType, AdminAccess.ClaimValue));
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, AdminAuthorizationResultHandler>();

        return services;
    }

    private static void ApplyAdminRole(ClaimsPrincipal principal, bool isAdmin)
    {
        foreach (var identity in principal.Identities)
        {
            foreach (var received in identity.FindAll(AdminAccess.ClaimType).ToList())
            {
                identity.RemoveClaim(received);
            }
        }

        if (isAdmin)
        {
            principal.AddIdentity(new ClaimsIdentity([new Claim(AdminAccess.ClaimType, AdminAccess.ClaimValue)]));
        }
    }
}