using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

public sealed class RequestOtpCodeTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static readonly string[] ThreeNumbers = ["612345601", "612345602", "612345603"];

    private readonly RecordingOtpSender _sender = new();
    private readonly FakeTimeProvider _time = new(Start);
    private string _connectionString = null!;
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        _connectionString = await postgres.CreateMigratedDatabase();
        _factory = Factory();
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task S4_a_valid_request_sends_a_code_and_answers_with_relative_durations()
    {
        var answer = await Post(Valid());

        Assert.Equal(HttpStatusCode.OK, answer.Status);
        Assert.Equal("""{"channel":"whatsapp","expiresInSeconds":300,"resendAfterSeconds":60}""", answer.Body);
        var message = Assert.Single(_sender.Sent);
        Assert.Equal("+237612345678", message.Phone.Value);
        Assert.Matches("^[0-9]{6}$", message.Code);
        Assert.Equal(1, await CountCodes());
    }

    [Fact]
    public async Task The_device_cookie_is_http_only_strict_secure_and_scoped_to_the_auth_routes_and_lasts_400_days()
    {
        var answer = await Post(Valid());

        var cookie = Assert.Single(answer.SetCookies, c => c.StartsWith("cvia_device=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/v1;", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"max-age={400 * 24 * 3600}", cookie, StringComparison.OrdinalIgnoreCase);
        var parts = CookieValue(cookie).Split('.');
        Assert.True(Guid.TryParse(parts[0], out _));
        Assert.Matches("^[0-9a-f]{64}$", parts[1]);
    }

    [Fact]
    public async Task A_known_device_keeps_its_cookie_and_its_codes_share_the_same_device()
    {
        var first = await Post(Valid());
        var device = DeviceOf(first);
        _time.Advance(TimeSpan.FromSeconds(60));

        var second = await Post(Valid(), cookie: $"cvia_device={device}");

        Assert.Equal(HttpStatusCode.OK, second.Status);
        Assert.Empty(second.SetCookies);
        Assert.Equal([device.Split('.')[0]], await DistinctDevices());
    }

    [Theory]
    [InlineData("pas-un-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task A_device_cookie_that_is_not_valid_is_replaced_by_a_new_one(string value)
    {
        var answer = await Post(Valid(), cookie: $"cvia_device={value}");

        Assert.Equal(HttpStatusCode.OK, answer.Status);
        Assert.NotEqual(value, DeviceOf(answer));
    }

    [Fact]
    public async Task A_device_cookie_that_is_a_bare_guid_is_forged_and_replaced_by_a_new_one()
    {
        var forged = Guid.CreateVersion7().ToString();

        var answer = await Post(Valid(), cookie: $"cvia_device={forged}");

        Assert.Equal(HttpStatusCode.OK, answer.Status);
        Assert.DoesNotContain(forged, DeviceOf(answer), StringComparison.Ordinal);
        Assert.NotEqual([forged], await DistinctDevices());
    }

    [Fact]
    public async Task A_device_cookie_with_a_tampered_signature_or_a_swapped_id_is_replaced_by_a_new_one()
    {
        var genuine = DeviceOf(await Post(Valid()));
        _time.Advance(TimeSpan.FromSeconds(60));
        var signature = genuine[(genuine.IndexOf('.') + 1)..];
        var tampered = genuine[..^1] + (genuine[^1] == '0' ? '1' : '0');
        var swapped = Guid.CreateVersion7() + "." + signature;

        foreach (var cookie in new[] { tampered, swapped })
        {
            var answer = await Post(Valid(), cookie: $"cvia_device={cookie}");

            Assert.Equal(HttpStatusCode.OK, answer.Status);
            Assert.NotEqual(cookie, DeviceOf(answer));
            _time.Advance(TimeSpan.FromSeconds(60));
        }
    }

    [Fact]
    public async Task I1_a_client_that_hangs_up_after_the_SMS_left_still_has_the_code_counted_and_the_resend_delay_applies()
    {
        using var hangUp = new CancellationTokenSource();
        _sender.AfterSend = async () =>
        {
            await hangUp.CancelAsync();
            await Task.Delay(500);
        };
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/otp/request")
        {
            Content = new StringContent(Valid(), System.Text.Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("X-CvIa-Request", "1");
        try
        {
            using var _ = await client.SendAsync(request, hangUp.Token);
        }
        catch (OperationCanceledException)
        {
        }

        await Task.Delay(1500, TestContext.Current.CancellationToken);
        _sender.AfterSend = null;
        var again = await Post(Valid());

        Assert.Single(_sender.Sent);
        Assert.Equal(1, await CountCodes());
        Assert.Equal("OTP_RESEND_TOO_EARLY", again.Code);
    }

    [Fact]
    public async Task I2_the_five_codes_of_one_device_do_not_stop_another_device_from_asking_for_the_same_number()
    {
        var device = $"cvia_device={DeviceOf(await Post(Valid()))}";
        for (var i = 1; i < 5; i++)
        {
            _time.Advance(TimeSpan.FromSeconds(60));
            await Post(Valid(), cookie: device);
        }

        _time.Advance(TimeSpan.FromSeconds(60));
        var sixthOfDevice = await Post(Valid(), cookie: device);
        var otherDevice = await Post(Valid());

        Assert.Equal("OTP_TOO_MANY_REQUESTS", sixthOfDevice.Code);
        Assert.Equal(HttpStatusCode.OK, otherDevice.Status);
    }

    [Fact]
    public async Task A_write_without_the_CSRF_header_is_refused_with_403_and_sends_nothing()
    {
        var answer = await Post(Valid(), csrf: false);

        Assert.Equal(HttpStatusCode.Forbidden, answer.Status);
        Assert.Equal("CSRF_HEADER_MISSING", answer.Code);
        Assert.Empty(_sender.Sent);
    }

    [Theory]
    [InlineData("""{"countryCode":"cm","nationalNumber":"612345678","channel":"whatsapp","uiLanguage":"fr","termsVersion":"2026-12-20"}""")]
    [InlineData("""{"countryCode":"CM","nationalNumber":"61234a678","channel":"whatsapp","uiLanguage":"fr","termsVersion":"2026-12-20"}""")]
    [InlineData("""{"countryCode":"CM","nationalNumber":"123","channel":"whatsapp","uiLanguage":"fr","termsVersion":"2026-12-20"}""")]
    [InlineData("""{"countryCode":"CM","nationalNumber":"612345678","channel":"telegram","uiLanguage":"fr","termsVersion":"2026-12-20"}""")]
    [InlineData("""{"countryCode":"CM","nationalNumber":"612345678","channel":"whatsapp","uiLanguage":"es","termsVersion":"2026-12-20"}""")]
    [InlineData("""{"countryCode":"CM","nationalNumber":"612345678","channel":"whatsapp","uiLanguage":"fr","termsVersion":"0123456789012345678901234567890123"}""")]
    [InlineData("""{"nationalNumber":"612345678","channel":"whatsapp","uiLanguage":"fr"}""")]
    [InlineData("""{"countryCode":"CM","nationalNumber":"612345678","channel":"whatsapp","uiLanguage":"fr","userId":"x"}""")]
    [InlineData("""not json""")]
    public async Task An_invalid_body_is_refused_with_400_and_sends_nothing(string json)
    {
        var answer = await PostRaw(json);

        Assert.Equal(HttpStatusCode.BadRequest, answer.Status);
        Assert.Empty(_sender.Sent);
        Assert.Empty(answer.SetCookies);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("2020-01-01")]
    public async Task S3_without_the_current_terms_the_answer_is_422_and_nothing_is_sent_nor_remembered(string? terms)
    {
        var answer = await Post(Valid(terms: terms));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, answer.Status);
        Assert.Equal("TERMS_NOT_ACCEPTED", answer.Code);
        Assert.Empty(_sender.Sent);
        Assert.Empty(answer.SetCookies);
        Assert.Equal(0, await CountCodes());
    }

    [Fact]
    public async Task S1_a_number_too_short_for_Cameroon_is_refused_with_PHONE_NUMBER_INVALID()
    {
        var answer = await Post(Valid(number: "61234567"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, answer.Status);
        Assert.Equal("PHONE_NUMBER_INVALID", answer.Code);
        Assert.Empty(_sender.Sent);
    }

    [Theory]
    [InlineData("CI")]
    [InlineData("ZZ")]
    public async Task R1_an_inactive_or_unknown_country_is_refused_with_COUNTRY_NOT_AVAILABLE(string country)
    {
        var answer = await Post(Valid(country: country, number: "0123456789"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, answer.Status);
        Assert.Equal("COUNTRY_NOT_AVAILABLE", answer.Code);
    }

    [Fact]
    public async Task R9_SMS_is_refused_in_Cameroon_where_only_WhatsApp_is_active()
    {
        var answer = await Post(Valid(channel: "sms"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, answer.Status);
        Assert.Equal("OTP_CHANNEL_UNAVAILABLE", answer.Code);
    }

    [Fact]
    public async Task S13_the_message_is_sent_in_English_when_the_visitor_chose_English()
    {
        await Post(Valid(language: "en"));

        Assert.Equal(UiLanguage.En, Assert.Single(_sender.Sent).Language);
    }

    [Fact]
    public async Task S11_two_different_numbers_get_the_same_answer()
    {
        var one = await Post(Valid());
        var other = await Post(Valid(number: "699999999"));

        Assert.Equal(one.Body, other.Body);
    }

    [Fact]
    public async Task S5_S6_a_second_code_is_refused_at_59_seconds_with_one_second_left_and_accepted_at_60()
    {
        var device = $"cvia_device={DeviceOf(await Post(Valid()))}";
        _time.Advance(TimeSpan.FromSeconds(59));

        var tooEarly = await Post(Valid(), cookie: device);
        _time.Advance(TimeSpan.FromSeconds(1));
        var onTime = await Post(Valid(), cookie: device);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, tooEarly.Status);
        Assert.Equal("OTP_RESEND_TOO_EARLY", tooEarly.Code);
        Assert.Equal(1, tooEarly.RetryAfterSeconds);
        Assert.Equal(HttpStatusCode.OK, onTime.Status);
        Assert.Equal(2, _sender.Sent.Count);
    }

    [Fact]
    public async Task S8_the_sixth_code_of_an_hour_is_refused_with_the_time_left_before_the_oldest_leaves_the_window()
    {
        var device = $"cvia_device={DeviceOf(await Post(Valid()))}";
        for (var i = 1; i < 5; i++)
        {
            _time.Advance(TimeSpan.FromSeconds(60));
            Assert.Equal(HttpStatusCode.OK, (await Post(Valid(), cookie: device)).Status);
        }

        _time.Advance(TimeSpan.FromSeconds(60));
        var sixth = await Post(Valid(), cookie: device);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, sixth.Status);
        Assert.Equal("OTP_TOO_MANY_REQUESTS", sixth.Code);
        Assert.Equal(3300, sixth.RetryAfterSeconds);
    }

    [Fact]
    public async Task S12_when_the_sending_fails_the_answer_is_503_nothing_is_counted_and_a_new_try_works_at_once()
    {
        _sender.FailWith = new OtpDeliveryFailed();

        var failed = await Post(Valid());
        _sender.FailWith = null;
        var retry = await Post(Valid());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.Status);
        Assert.Equal("OTP_DELIVERY_FAILED", failed.Code);
        Assert.Empty(failed.SetCookies);
        Assert.Equal(HttpStatusCode.OK, retry.Status);
        Assert.Equal(1, await CountCodes());
    }

    [Fact]
    public async Task S14_a_double_tap_sends_only_one_code()
    {
        _sender.Delay = TimeSpan.FromMilliseconds(400);

        var answers = await Task.WhenAll(Post(Valid()), Post(Valid()));

        Assert.Single(answers, a => a.Status == HttpStatusCode.OK);
        Assert.Single(answers, a => a.Code == "OTP_RESEND_TOO_EARLY");
        Assert.Single(_sender.Sent);
        Assert.Equal(1, await CountCodes());
    }

    [Fact]
    public async Task The_per_IP_limiter_answers_429_after_its_hourly_limit()
    {
        await using var limited = Factory(new Dictionary<string, string> { ["RateLimiting:OtpRequestsPerIpPerHour"] = "2" });

        var first = await Post(Valid(country: "ZZ"), limited);
        var second = await Post(Valid(country: "ZZ"), limited);
        var third = await Post(Valid(country: "ZZ"), limited);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, first.Status);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.Status);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.Status);
        Assert.Equal("TOO_MANY_REQUESTS", third.Code);
    }

    [Fact]
    public async Task UC111_R1_a_Cameroonian_code_goes_to_Meta_when_WhatsApp_is_the_sender()
    {
        using var meta = new FakeMeta();
        await using var whatsApp = WithMeta(meta);

        var answer = await Send(whatsApp, Valid(), cookie: null, csrf: true);

        Assert.Equal(HttpStatusCode.OK, answer.Status);
        var sent = Assert.Single(meta.Requests);
        Assert.Equal("https://graph.facebook.com/v23.0/104567890123456/messages", sent.Url.AbsoluteUri);
        Assert.Contains("\"to\":\"237612345678\"", sent.Body, StringComparison.Ordinal);
        Assert.Equal(1, await CountCodes());
    }

    [Fact]
    public async Task UC111_R3_when_Meta_refuses_the_token_the_answer_is_503_and_nothing_is_counted()
    {
        using var meta = new FakeMeta { Answer = _ => FakeMeta.Reply(HttpStatusCode.Unauthorized, """{"error":{"code":190}}""") };
        await using var whatsApp = WithMeta(meta);

        var answer = await Send(whatsApp, Valid(), cookie: null, csrf: true);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "OTP_DELIVERY_FAILED"), (answer.Status, answer.Code));
        Assert.Single(meta.Requests);
        Assert.Equal(0, await CountCodes());

        // Refus net : on peut redemander aussitôt.
        meta.Answer = _ => FakeMeta.Reply(HttpStatusCode.OK, FakeMeta.Accepted);
        Assert.Equal(HttpStatusCode.OK, (await Send(whatsApp, Valid(), cookie: null, csrf: true)).Status);
        Assert.Equal(1, await CountCodes());
    }

    [Fact]
    public async Task UC111_R9_when_codes_are_closed_the_answer_is_503_with_its_own_code_and_nothing_is_kept()
    {
        await using var closed = new CvIaApiFactory(
            _connectionString, settings: new Dictionary<string, string> { ["Identity:Otp:Sender"] = "Closed" });

        var answer = await Send(closed, Valid(), cookie: null, csrf: true);
        var again = await Send(closed, Valid(), cookie: null, csrf: true);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "OTP_SENDING_CLOSED"), (answer.Status, answer.Code));
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "OTP_SENDING_CLOSED"), (again.Status, again.Code));
        Assert.Empty(answer.SetCookies);
        Assert.Equal(0, await CountCodes());
    }

    [Fact]
    public async Task UC111_R4_once_the_budget_of_the_country_is_used_the_answer_is_429_with_Retry_After()
    {
        await using var capped = Factory(new Dictionary<string, string> { ["Identity:Otp:DailyBudgetPerCountry"] = "1" });
        await Post(Valid(), capped);
        _time.Advance(TimeSpan.FromHours(1));

        using var client = capped.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/otp/request")
        {
            Content = new StringContent(Valid(number: "699999999"), System.Text.Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("X-CvIa-Request", "1");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("OTP_DAILY_BUDGET_REACHED", problem.RootElement.GetProperty("code").GetString());
        Assert.Equal(82800, problem.RootElement.GetProperty("retryAfterSeconds").GetInt32());
        Assert.Equal(TimeSpan.FromSeconds(82800), response.Headers.RetryAfter?.Delta);
        Assert.Single(_sender.Sent);
        Assert.Equal(1, await CountCodes());
    }

    [Fact]
    public async Task UC111_R3_when_Meta_is_too_slow_the_code_is_kept_and_counted_and_nothing_is_sent_again()
    {
        using var meta = new FakeMeta
        {
            Answer = async cancellationToken =>
            {
                await Task.Delay(TimeSpan.FromSeconds(30), cancellationToken);
                return await FakeMeta.Reply(HttpStatusCode.OK, FakeMeta.Accepted);
            },
        };
        await using var whatsApp = WithMeta(meta);

        var first = await Send(whatsApp, Valid(), cookie: null, csrf: true);
        var again = await Send(whatsApp, Valid(), cookie: null, csrf: true);

        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal("OTP_RESEND_TOO_EARLY", again.Code);
        Assert.Equal(1, await CountCodes());
        Assert.Single(meta.Requests);
    }

    [Fact]
    public async Task UC111_a_passing_database_failure_at_the_first_commit_never_sends_a_second_message()
    {
        var failure = new FailingFirstCommit();
        await using var shaky = new CvIaApiFactory(_connectionString, configureServices: services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_sender);
            services.ConfigureDbContext<CvIaDbContext>(options => options.AddInterceptors(failure));
        });

        var answer = await Post(Valid(), shaky);

        Assert.True(failure.HasFailed);
        Assert.Equal(HttpStatusCode.OK, answer.Status);
        Assert.Single(_sender.Sent);
        Assert.Equal(1, await CountCodes());
    }

    [Fact]
    public async Task UC111_no_database_connection_is_held_while_the_message_is_being_sent()
    {
        var release = new TaskCompletionSource();
        _sender.AfterSend = () => release.Task;
        await using var narrow = new CvIaApiFactory(_connectionString + ";Maximum Pool Size=2", configureServices: services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_sender);
        });
        var requests = ThreeNumbers.Select(number => Post(Valid(number: number), narrow)).ToList();
        for (var i = 0; i < 100 && _sender.Sent.Count < 3; i++)
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        using var client = narrow.CreateClient();
        var countries = client.GetAsync(new Uri("/api/v1/countries", UriKind.Relative), TestContext.Current.CancellationToken);
        var first = await Task.WhenAny(countries, Task.Delay(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken));
        var sent = _sender.Sent.Count;
        release.SetResult();
        await Task.WhenAll(requests);

        Assert.Same(countries, first);
        Assert.Equal(3, sent);
        Assert.Equal(HttpStatusCode.OK, (await countries).StatusCode);
    }

    [Fact]
    public async Task UC111_R4_with_a_budget_of_ten_a_new_visitor_stops_at_seven_but_a_confirmed_phone_still_gets_its_code()
    {
        await using var capped = Factory(new Dictionary<string, string> { ["Identity:Otp:DailyBudgetPerCountry"] = "10" });
        var first = await Post(Valid(), capped);
        var device = $"cvia_device={DeviceOf(first)}";
        await SignIn(capped, device, _sender.Sent[^1].Code);
        for (var i = 1; i < 7; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await Post(Valid(number: $"69999990{i}"), capped)).Status);
        }

        _time.Advance(TimeSpan.FromSeconds(60));
        var newVisitor = await Post(Valid(number: "699999908"), capped);
        var registeredFromAnUnknownPhone = await Post(Valid(), capped);
        var confirmed = await Send(capped, Valid(), device, csrf: true);

        Assert.Equal(HttpStatusCode.TooManyRequests, newVisitor.Status);
        Assert.Equal((newVisitor.Status, newVisitor.Code), (registeredFromAnUnknownPhone.Status, registeredFromAnUnknownPhone.Code));
        Assert.Equal(HttpStatusCode.OK, confirmed.Status);
    }

    [Fact]
    public async Task UC111_R4_an_address_has_a_daily_limit_on_top_of_the_hourly_one()
    {
        await using var limited = Factory(new Dictionary<string, string> { ["RateLimiting:OtpRequestsPerIpPerDay"] = "2" });

        var first = await Post(Valid(country: "ZZ"), limited);
        var second = await Post(Valid(country: "ZZ"), limited);
        var third = await Post(Valid(country: "ZZ"), limited);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, first.Status);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.Status);
        Assert.Equal((HttpStatusCode.TooManyRequests, "TOO_MANY_REQUESTS"), (third.Status, third.Code));
    }

    [Fact]
    public async Task The_clear_code_and_the_number_are_never_written_to_the_database()
    {
        await Post(Valid());
        var code = Assert.Single(_sender.Sent).Code;

        var dump = await DumpOfCodeTables();

        Assert.DoesNotContain(code, dump, StringComparison.Ordinal);
        Assert.DoesNotContain("612345678", dump, StringComparison.Ordinal);
    }

    // --- Mise en place ---

    private CvIaApiFactory Factory(Dictionary<string, string>? settings = null) =>
        new(_connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_sender);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
        }, settings: settings);

    /// <summary>Le vrai envoi WhatsApp, choisi par la configuration ; seul le transport est simulé.</summary>
    private CvIaApiFactory WithMeta(FakeMeta meta) =>
        new(_connectionString,
            configureServices: services => services.AddHttpClient("whatsapp").ConfigurePrimaryHttpMessageHandler(() => meta),
            settings: new Dictionary<string, string>
            {
                ["Identity:Otp:Sender"] = "WhatsApp",
                ["Identity:Otp:WhatsApp:PhoneNumberId"] = "104567890123456",
                ["Identity:Otp:WhatsApp:AccessToken"] = "jeton-de-test",
                ["Identity:Otp:WhatsApp:ApiVersion"] = "v23.0",
                ["Identity:Otp:WhatsApp:TemplateName"] = "code_cvia",
                ["Identity:Otp:DailyBudgetPerCountry"] = "200",
            });

    private static async Task SignIn(CvIaApiFactory factory, string deviceCookie, string code)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/otp/verify")
        {
            Content = JsonContent.Create(new { phoneNumber = "+237612345678", code }),
        };
        request.Headers.Add("X-CvIa-Request", "1");
        request.Headers.Add("Cookie", deviceCookie);
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>La première validation de transaction échoue comme une coupure passagère : la stratégie de la base rejoue.</summary>
    private sealed class FailingFirstCommit : DbTransactionInterceptor
    {
        public bool HasFailed { get; private set; }

        public override ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction, TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        {
            if (!HasFailed)
            {
                HasFailed = true;
                throw new NpgsqlException("Panne passagère.", new TimeoutException());
            }

            return ValueTask.FromResult(result);
        }
    }

    private static string Valid(string country = "CM", string number = "612345678", string channel = "whatsapp", string language = "fr", string? terms = CvIaApiFactory.TermsVersion) =>
        JsonSerializer.Serialize(new Dictionary<string, string?>
        {
            ["countryCode"] = country,
            ["nationalNumber"] = number,
            ["channel"] = channel,
            ["uiLanguage"] = language,
            ["termsVersion"] = terms,
        }.Where(pair => pair.Value is not null).ToDictionary());

    private Task<Answer> Post(string json, string? cookie = null, bool csrf = true) => Send(_factory, json, cookie, csrf);

    private static Task<Answer> Post(string json, CvIaApiFactory factory) => Send(factory, json, cookie: null, csrf: true);

    private Task<Answer> PostRaw(string json) => Send(_factory, json, cookie: null, csrf: true);

    private static async Task<Answer> Send(CvIaApiFactory factory, string json, string? cookie, bool csrf)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/otp/request")
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
        };
        if (csrf)
        {
            request.Headers.Add("X-CvIa-Request", "1");
        }

        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        string? code = null;
        int? retryAfter = null;
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            using var problem = JsonDocument.Parse(body);
            code = problem.RootElement.TryGetProperty("code", out var c) ? c.GetString() : null;
            retryAfter = problem.RootElement.TryGetProperty("retryAfterSeconds", out var r) ? r.GetInt32() : null;
        }

        var cookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToList() : [];
        return new Answer(response.StatusCode, body, code, retryAfter, cookies);
    }

    private static string DeviceOf(Answer answer) =>
        CookieValue(Assert.Single(answer.SetCookies, c => c.StartsWith("cvia_device=", StringComparison.Ordinal)));

    private static string CookieValue(string setCookie) => setCookie.Split(';')[0].Split('=')[1];

    private async Task<int> CountCodes() => await Scalar<int>("SELECT count(*)::int FROM one_time_codes");

    private async Task<List<string>> DistinctDevices()
    {
        await using var connection = await Open();
        await using var command = new NpgsqlCommand("SELECT DISTINCT device_id::text FROM one_time_codes", connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var devices = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            devices.Add(reader.GetString(0));
        }

        return devices;
    }

    private async Task<string> DumpOfCodeTables() => await Scalar<string>(
        "SELECT coalesce(string_agg(c::text, ' '), '') || coalesce((SELECT string_agg(x::text, ' ') FROM one_time_code_contexts x), '') FROM one_time_codes c");

    private async Task<T> Scalar<T>(string sql)
    {
        await using var connection = await Open();
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    private async Task<NpgsqlConnection> Open()
    {
        var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        return connection;
    }

    private sealed record Answer(HttpStatusCode Status, string Body, string? Code, int? RetryAfterSeconds, List<string> SetCookies);
}