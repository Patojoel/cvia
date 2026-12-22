using CvIa.Api.Identity.Cookies;
using CvIa.Api.Identity.Google;
using CvIa.Api.Identity.Mappers;
using CvIa.Api.Identity.Requests;
using CvIa.Api.Identity.Responses;
using CvIa.Api.Shared.RateLimiting;
using CvIa.Application.Identity.Commands.ChangeCountry;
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

        // Exception validée : le jeton vient du cookie cvia_rt seulement, les nouveaux jetons repartent en cookies.
        // Anonyme : l'accès court est échu par définition, la preuve est le cookie de renouvellement.
        auth.MapPost("/session/refresh", async (HttpRequest request, HttpResponse response, ICommandDispatcher commands,
                IOptions<IdentityCookiesOptions> cookies, TimeProvider clock, CancellationToken ct) =>
                SessionCookies.Renewed(
                    response, await commands.Send(RenewSessionMapper.ToCommand(SessionCookies.ReadRefreshToken(request)), ct), cookies, clock))
            .AddEndpointFilter<ClearSessionCookiesOnRefusalFilter>()
            .AddEndpointFilter<RequireRefreshCookieFilter>()
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Session)
            .WithName("RenewSession")
            .WithSummary("Renouveler la session avec le cookie de renouvellement")
            .Produces<RenewSessionBody>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // Anonyme : doit marcher avec un accès échu. 204, et les cookies de session sont effacés quelle que soit l'issue
        // (ClearSessionCookiesAlwaysFilter).
        auth.MapDelete("/session", async (HttpRequest request, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(LogOutMapper.ToCommand(SessionCookies.ReadRefreshToken(request)), ct);
                return TypedResults.NoContent();
            })
            .AddEndpointFilter<ClearSessionCookiesAlwaysFilter>()
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Session)
            .WithName("LogOut")
            .WithSummary("Se déconnecter : termine la session et efface les cookies")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // Anonyme : le jeton du lien est la preuve (C1). 204 sans corps ; les erreurs disent pourquoi (lien inconnu, expiré, adresse prise).
        auth.MapPost("/email/confirm", async (ConfirmEmailRequest body, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(ConfirmEmailMapper.ToCommand(body), ct);
                return TypedResults.NoContent();
            })
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.AuthPerIp)
            .WithName("ConfirmEmail")
            .WithSummary("Confirmer son e-mail avec le lien reçu")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // Exception validée : navigations du navigateur (302), pas des appels fetch ; les cookies de session sont posés au retour.
        var google = auth.MapGroup("/google");
        google.MapGet("/start", ([AsParameters] GoogleStartRequest query, HttpContext context, GoogleSignInFlow flow) => flow.Start(query, context))
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.AuthPerIp)
            .WithName("StartGoogleSignIn")
            .WithSummary("Démarrer la connexion Google : redirige vers Google (ou, avec le fake, directement vers le retour)")
            .Produces(StatusCodes.Status302Found)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        google.MapGet("/callback", ([AsParameters] GoogleCallbackRequest query, HttpRequest request, HttpResponse response,
                ICommandDispatcher commands, GoogleSignInFlow flow, CancellationToken ct) => flow.Callback(query, request, response, commands, ct))
            .AddEndpointFilter<RedirectOnDomainErrorFilter>()
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.AuthPerIp)
            .WithName("CompleteGoogleSignIn")
            .WithSummary("Retour de Google : pose les cookies de session puis redirige vers le front (/app ou /auth?error=CODE)")
            .Produces(StatusCodes.Status302Found)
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

        // 204 sans corps, y compris si la langue est déjà active (UC-007a R3). Le compte est celui du jeton.
        api.MapPut("/me/ui-language", async (ChangeUiLanguageRequest body, ICurrentUser user, ICommandDispatcher commands,
                CancellationToken ct) =>
            {
                await commands.Send(ChangeUiLanguageMapper.ToCommand(body, user), ct);
                return TypedResults.NoContent();
            })
            .RequireAuthorization()
            .WithTags("Me")
            .WithName("ChangeUiLanguage")
            .WithSummary("Changer la langue de l'interface du compte connecté")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        // 204 sans corps. Le compte est celui du jeton. 3 envois par compte et par heure (UC-008 A6).
        api.MapPut("/me/email", async (RequestEmailConfirmationRequest body, ICurrentUser user, ICommandDispatcher commands,
                CancellationToken ct) =>
            {
                await commands.Send(RequestEmailConfirmationMapper.ToCommand(body, user), ct);
                return TypedResults.NoContent();
            })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.EmailPerUser)
            .WithTags("Me")
            .WithName("RequestEmailConfirmation")
            .WithSummary("Ajouter un e-mail au compte connecté et lui envoyer le lien de confirmation")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // UC-012. Même exception que /auth/otp/request : il pose le cookie de l'appareil, qui ne sort jamais dans le corps.
        api.MapPost("/me/phone-number/code", async (RequestPhoneNumberCodeRequest body, ICurrentUser user, HttpRequest request,
                HttpResponse response, ICommandDispatcher commands, DeviceCookie device, CancellationToken ct) =>
            {
                var result = await commands.Send(RequestPhoneNumberCodeMapper.ToCommand(body, user, device.Read(request)), ct);
                if (result.DeviceIsNew)
                {
                    device.Write(response, result.DeviceId);
                }

                return new RequestOtpCodeBody(result.Channel, result.ExpiresInSeconds, result.ResendAfterSeconds);
            })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.OtpPerIp)
            .WithTags("Me")
            .WithName("RequestPhoneNumberCode")
            .WithSummary("Envoyer le code qui prouve le numéro à ajouter au compte connecté")
            .Produces<RequestOtpCodeBody>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // 204 sans corps, y compris pour un rejeu (UC-012 R12). Le compte est celui du jeton, l'appareil celui du cookie.
        api.MapPut("/me/phone-number", async (AddPhoneNumberRequest body, ICurrentUser user, HttpRequest request,
                ICommandDispatcher commands, DeviceCookie device, CancellationToken ct) =>
            {
                await commands.Send(AddPhoneNumberMapper.ToCommand(body, user, device.Read(request)), ct);
                return TypedResults.NoContent();
            })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.AuthPerIp)
            .WithTags("Me")
            .WithName("AddPhoneNumber")
            .WithSummary("Vérifier le code reçu et ajouter le numéro au compte connecté")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-010. Comme /me/phone-number/code : il pose le cookie de l'appareil. Le code part sur le numéro du compte, dans sa langue.
        api.MapPost("/me/deletion/code", async (RequestAccountDeletionCodeRequest body, ICurrentUser user, HttpRequest request,
                HttpResponse response, ICommandDispatcher commands, DeviceCookie device, CancellationToken ct) =>
            {
                var result = await commands.Send(AccountDeletionMapper.ToCommand(body, user, device.Read(request)), ct);
                if (result.DeviceIsNew)
                {
                    device.Write(response, result.DeviceId);
                }

                return new RequestOtpCodeBody(result.Channel, result.ExpiresInSeconds, result.ResendAfterSeconds);
            })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.OtpPerIp)
            .WithTags("Me")
            .WithName("RequestAccountDeletionCode")
            .WithSummary("Envoyer au numéro du compte connecté le code qui confirmera sa suppression")
            .Produces<RequestOtpCodeBody>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        // UC-010 R4, R5 : sans retour. Le compte est bloqué tout de suite ; les cookies de session sont effacés.
        api.MapPost("/me/deletion", async (DeleteAccountRequest body, ICurrentUser user, HttpRequest request, HttpResponse response,
                ICommandDispatcher commands, DeviceCookie device, IOptions<IdentityCookiesOptions> cookies, CancellationToken ct) =>
            {
                var result = await commands.Send(AccountDeletionMapper.ToCommand(body, user, device.Read(request)), ct);
                SessionCookies.Cleared(response, cookies);
                return new AccountDeletionBody(result.PurgeAfter);
            })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitPolicies.AuthPerIp)
            .WithTags("Me")
            .WithName("DeleteAccount")
            .WithSummary("Confirmer avec le code reçu la suppression du compte connecté (sans retour, effacé 30 jours plus tard)")
            .Produces<AccountDeletionBody>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        // UC-007b : 204 sans corps, y compris pour le pays déjà actif (R2).
        api.MapPut("/me/country", async (ChangeCountryRequest body, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
            {
                await commands.Send(new ChangeCountryCommand(user.UserId, body.CountryCode), ct);
                return TypedResults.NoContent();
            })
            .RequireAuthorization()
            .WithTags("Me")
            .WithName("ChangeCountry")
            .WithSummary("Changer le pays du compte connecté (un pays actif, au plus tous les 30 jours, hors paiement en attente)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return api;
    }
}