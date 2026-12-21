using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace CvIa.Api.Shared.RateLimiting;

internal static class RateLimitingExtensions
{
    private const int SegmentsPerWindow = 6;

    /// <summary>Politiques <c>otp-ip</c> et <c>auth-ip</c> (fenêtre glissante par IP) ; un refus répond 429 en ProblemDetails.</summary>
    public static IServiceCollection AddRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<RateLimitingOptions>()
            .BindConfiguration(RateLimitingOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<RateLimitingOptions>>((limiter, settings) =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(RateLimitPolicies.OtpPerIp, context =>
                PerIp(context, settings.Value.OtpRequestsPerIpPerHour, TimeSpan.FromHours(1)));
            limiter.AddPolicy(RateLimitPolicies.AuthPerIp, context =>
                PerIp(context, settings.Value.AuthRequestsPerIpPerMinute, TimeSpan.FromMinutes(1)));
            limiter.OnRejected = WriteRejection;
        });

        return services;
    }

    private static RateLimitPartition<string> PerIp(HttpContext context, int permits, TimeSpan window) =>
        RateLimitPartition.GetSlidingWindowLimiter(
            ClientKey(context.Connection.RemoteIpAddress),
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = window,
                SegmentsPerWindow = SegmentsPerWindow,
                QueueLimit = 0,
            });

    // Un foyer ou un opérateur reçoit un /64 entier en IPv6 : compter chaque adresse laisserait l'attaquant changer de compteur à volonté.
    private static string ClientKey(IPAddress? address)
    {
        if (address is null)
        {
            return "unknown";
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? "v6:" + Convert.ToHexString(address.GetAddressBytes().AsSpan(0, 8))
            : address.ToString();
    }

    // Une fenêtre glissante ne donne pas son délai : on annonce la fenêtre entière, la borne haute sûre.
    private static TimeSpan WindowOf(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == RateLimitPolicies.OtpPerIp
            ? TimeSpan.FromHours(1)
            : TimeSpan.FromMinutes(1);

    private static async ValueTask WriteRejection(OnRejectedContext rejected, CancellationToken cancellationToken)
    {
        var context = rejected.HttpContext;
        var retryAfter = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var delay) ? delay : WindowOf(context);
        context.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Detail = "Trop de requêtes. Réessaie plus tard.",
        };
        problem.Extensions["code"] = "TOO_MANY_REQUESTS";
        await context.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(
            new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
    }
}