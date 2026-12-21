using CvIa.Api.Identity.Cookies;
using CvIa.Api.Identity.Mappers;
using CvIa.Api.Identity.Requests;
using CvIa.Api.Identity.Responses;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.Identity.Queries.ListActiveCountries;
using CvIa.Application.Shared;

using Microsoft.Extensions.Options;

namespace CvIa.Api.Identity;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentity(this IEndpointRouteBuilder api)
    {
        api.MapGet("/countries", (IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new ListActiveCountriesQuery(), ct))
            .AllowAnonymous()
            .WithTags("Countries")
            .WithName("ListActiveCountries")
            .WithSummary("Lister les pays ouverts au service")
            .Produces<IReadOnlyList<CountryReadModel>>();

        var auth = api.MapGroup("/auth").WithTags("Auth");

        // Exception validée à « un endpoint = une expression » : il pose le cookie de l'appareil, et ce cookie
        // ne sort jamais dans le corps.
        auth.MapPost("/otp/request", async (RequestOtpCodeRequest body, HttpRequest request, HttpResponse response,
                ICommandDispatcher commands, DeviceCookie device, CancellationToken ct) =>
            {
                var result = await commands.Send(RequestOtpCodeMapper.ToCommand(body, device.Read(request)), ct);
                if (result.DeviceIsNew)
                {
                    device.Write(response, result.DeviceId);
                }

                return new RequestOtpCodeBody(result.Channel, result.ExpiresInSeconds, result.ResendAfterSeconds);
            })
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.OtpPerIp)
            .WithName("RequestOtpCode")
            .WithSummary("Demander un code OTP par SMS ou WhatsApp")
            .Produces<RequestOtpCodeBody>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // Exception validée : les jetons sortent en cookies HttpOnly (SessionCookies), jamais dans le corps.
        auth.MapPost("/otp/verify", async (SignInWithOtpRequest body, HttpRequest request, HttpResponse response,
                ICommandDispatcher commands, DeviceCookie device, IOptions<IdentityCookiesOptions> cookies, TimeProvider clock,
                CancellationToken ct) =>
                SessionCookies.SignedIn(
                    response, await commands.Send(SignInWithOtpMapper.ToCommand(body, device.Read(request)), ct), cookies, clock))
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.AuthPerIp)
            .WithName("SignInWithOtp")
            .WithSummary("Vérifier le code reçu et ouvrir la session (cookies)")
            .Produces<SignInWithOtpBody>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        api.MapGet("/me", (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
                queries.Send(new GetMeQuery(user.UserId), ct))
            .RequireAuthorization()
            .WithTags("Me")
            .WithName("GetMe")
            .WithSummary("Lire le profil de l'utilisateur connecté")
            .Produces<MeReadModel>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return api;
    }
}