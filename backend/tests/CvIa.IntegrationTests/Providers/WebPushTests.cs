using System.Globalization;
using System.Net;
using System.Security.Cryptography;

using CvIa.Application.Notifications.Ports;
using CvIa.Infrastructure.Notifications.Push;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CvIa.IntegrationTests.Providers;

/// <summary>La notification d'un navigateur : signée par nos clés (VAPID), vide, et ce que veut dire la réponse du service.</summary>
public sealed class WebPushTests
{
    private const string Endpoint = "https://fcm.googleapis.com/fcm/send/abc";

    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task The_message_is_empty_and_signed_for_the_push_service_only()
    {
        var options = Keys();
        var service = new PushService(HttpStatusCode.Created);

        Assert.Equal(PushDelivery.Sent, await Push(options, service).Send(Endpoint, TestContext.Current.CancellationToken));

        Assert.Equal((Endpoint, 0L, "43200"), (service.Url, service.Length, service.TimeToLive));
        var parts = service.Authorization!["vapid ".Length..].Split(", ");
        Assert.Equal($"k={options.PublicKey}", parts[1]);
        using var key = options.CreateKey();
        var token = await new JsonWebTokenHandler().ValidateTokenAsync(parts[0]["t=".Length..], new TokenValidationParameters
        {
            IssuerSigningKey = new ECDsaSecurityKey(key),
            ValidAudience = "https://fcm.googleapis.com",
            ValidateIssuer = false,
            ValidateLifetime = false,
        });
        Assert.True(token.IsValid, token.Exception?.Message);
        Assert.Equal("mailto:support@exemple.test", token.Claims["sub"]);
        Assert.Equal(Now.AddHours(12).ToUnixTimeSeconds(), Convert.ToInt64(token.Claims["exp"], CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, PushDelivery.Gone)]
    [InlineData(HttpStatusCode.Gone, PushDelivery.Gone)]
    [InlineData(HttpStatusCode.TooManyRequests, PushDelivery.Failed)]
    [InlineData(HttpStatusCode.Forbidden, PushDelivery.Failed)]
    [InlineData(null, PushDelivery.Failed)]
    public async Task Only_a_browser_that_left_is_forgotten(HttpStatusCode? answer, PushDelivery expected) =>
        Assert.Equal(expected, await Push(Keys(), new PushService(answer)).Send(Endpoint, TestContext.Current.CancellationToken));

    [Fact]
    public void Without_keys_push_is_off_and_wrong_keys_stop_the_start()
    {
        var validator = new PushOptionsValidator();
        var good = Keys();
        Assert.Null(Push(new PushOptions(), new PushService(HttpStatusCode.Created)).PublicKey);
        Assert.True(validator.Validate(null, new PushOptions()).Succeeded);
        Assert.True(validator.Validate(null, good).Succeeded);
        Assert.True(validator.Validate(null, new PushOptions { PublicKey = good.PublicKey, PrivateKey = Keys().PrivateKey, Subject = good.Subject }).Failed);
        Assert.True(validator.Validate(null, new PushOptions { PublicKey = good.PublicKey, PrivateKey = good.PrivateKey }).Failed);
        Assert.True(validator.Validate(null, new PushOptions { PublicKey = good.PublicKey, Subject = good.Subject }).Failed);
        Assert.True(validator.Validate(null, new PushOptions { PublicKey = "abc", PrivateKey = "abc", Subject = good.Subject }).Failed);
    }

    private static WebPush Push(PushOptions options, PushService service) =>
        new(service, Options.Create(options), new FakeTimeProvider(Now), NullLogger<WebPush>.Instance);

    private static PushOptions Keys()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parameters = key.ExportParameters(includePrivateParameters: true);
        return new PushOptions
        {
            PublicKey = Base64UrlEncoder.Encode([4, .. parameters.Q.X!, .. parameters.Q.Y!]),
            PrivateKey = Base64UrlEncoder.Encode(parameters.D),
            Subject = "mailto:support@exemple.test",
        };
    }

    /// <summary>Le service de notifications d'un navigateur ; sans réponse, il est injoignable.</summary>
    private sealed class PushService(HttpStatusCode? answer) : HttpMessageHandler, IHttpClientFactory
    {
        public string? Url { get; private set; }

        public string? Authorization { get; private set; }

        public string? TimeToLive { get; private set; }

        public long? Length { get; private set; }

        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Url = request.RequestUri!.ToString();
            Authorization = request.Headers.GetValues("Authorization").Single();
            TimeToLive = request.Headers.GetValues("TTL").Single();
            Length = request.Content?.Headers.ContentLength;
            return answer is { } status ? Task.FromResult(new HttpResponseMessage(status)) : throw new HttpRequestException("injoignable");
        }
    }
}