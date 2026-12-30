using CvIa.Api.Shared.Logging;

using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Compact;
using Serilog.Parsing;

namespace CvIa.IntegrationTests.Logging;

public sealed class PersonalDataMaskingTests
{
    [Fact]
    public void Masks_an_email_found_anywhere_in_a_logged_value()
    {
        var logged = Log("Envoi à {Recipient}", "Jean <jean.dupont@example.com>");

        Assert.Equal("Envoi à \"Jean <j***@example.com>\"", logged);
    }

    [Fact]
    public void Keeps_only_the_last_two_digits_of_a_phone_number()
    {
        var logged = Log("OTP envoyé au {PhoneNumber}", "+237699112233");

        Assert.Equal("OTP envoyé au \"***33\"", logged);
    }

    [Theory]
    [InlineData("/api/v1/public/Ab3dEf6hIj9kLm2nOp5q_-", "/api/v1/public/***")]
    [InlineData("/api/v1/public/Ab3dEf6hIj9kLm2nOp5q_-/photo", "/api/v1/public/***/photo")]
    [InlineData("https://exemple.test/p/Ab3dEf6hIj9kLm2nOp5q_-", "https://exemple.test/p/***")]
    [InlineData("/api/v1/public/portfolios/mireille-etoa", "/api/v1/public/portfolios/***")]
    [InlineData("/api/v1/public/portfolios/mireille-etoa/photo", "/api/v1/public/portfolios/***/photo")]
    [InlineData("/api/v1/me/portfolio/addresses/Mireille%20Étoa", "/api/v1/me/portfolio/addresses/***")]
    [InlineData("/api/v1/me/portfolio/projects", "/api/v1/me/portfolio/projects")]
    public void Hides_the_token_of_a_public_page_in_an_address(string path, string masked) =>
        Assert.Equal($"GET \"{masked}\"", Log("GET {RequestPath}", path));

    [Theory]
    [InlineData("Otp")]
    [InlineData("Password")]
    [InlineData("RefreshToken")]
    [InlineData("ApiSecret")]
    [InlineData("Authorization")]
    [InlineData("Cookie")]
    [InlineData("Code")]
    [InlineData("ApiKey")]
    [InlineData("IdempotencyKey")]
    public void Hides_secrets_entirely(string propertyName)
    {
        var logged = Log($"Valeur : {{{propertyName}}}", "482913");

        Assert.Equal("Valeur : \"***\"", logged);
    }

    [Fact]
    public void Leaves_ids_and_ordinary_values_untouched()
    {
        var logged = Log("CV {TailoredCvId} généré en {ElapsedMs} ms", "0193d5a0-0000-7000-8000-000000000001", 1234);

        Assert.Equal("CV \"0193d5a0-0000-7000-8000-000000000001\" généré en 1234 ms", logged);
    }

    [Fact]
    public void Masks_a_phone_number_nested_in_a_destructured_object()
    {
        var logged = Log("Utilisateur {@User}", new { Name = "Awa", Contact = new { Phone = "+237699112233" } });

        Assert.DoesNotContain("699112233", logged, StringComparison.Ordinal);
        Assert.Contains("***33", logged, StringComparison.Ordinal);
        Assert.Contains("Awa", logged, StringComparison.Ordinal);
    }

    [Fact]
    public void Hides_secrets_found_in_dictionaries_and_nested_objects()
    {
        var headers = new Dictionary<string, string> { ["Authorization"] = "Bearer abc.def", ["Accept"] = "json" };

        var logged = Log("En-têtes {@Headers} et {@Request}", headers, new { Url = "/x", Cookie = "session=abc" });

        Assert.DoesNotContain("abc", logged, StringComparison.Ordinal);
        Assert.Contains("json", logged, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("To")]
    [InlineData("Msisdn")]
    [InlineData("Recipient")]
    public void Treats_these_names_as_phone_numbers(string propertyName)
    {
        var logged = Log($"Envoi à {{{propertyName}}}", "+237699112233");

        Assert.Equal("Envoi à \"***33\"", logged);
    }

    [Fact]
    public void Masks_a_phone_number_found_by_value_in_any_text()
    {
        var logged = Log("Appel de {Caller}", "client +237699112233 hier");

        Assert.Equal("Appel de \"client ***33 hier\"", logged);
    }

    [Fact]
    public void Leaves_guids_durations_and_long_numbers_untouched()
    {
        var id = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");

        var logged = Log("{Id} {Elapsed} {Big} {Text}", id, TimeSpan.FromMilliseconds(1234.5), 237699112233L, "0193d5a0-0000-7000-8000-000000000001");

        Assert.Equal("0193d5a0-0000-7000-8000-000000000001 00:00:01.2345000 237699112233 \"0193d5a0-0000-7000-8000-000000000001\"", logged);
    }

    [Fact]
    public void Keeps_status_codes_and_business_error_codes_readable()
    {
        var logged = Log("{StatusCode} {ErrorCode}", 422, "INSUFFICIENT_CREDITS");

        Assert.Equal("422 \"INSUFFICIENT_CREDITS\"", logged);
    }

    [Fact]
    public void Masks_personal_data_in_an_exception_but_keeps_its_type_and_stack()
    {
        var json = FormatAsJson(Thrown("tel +237699112233 mail a.b@example.com"));

        Assert.DoesNotContain("699112233", json, StringComparison.Ordinal);
        Assert.DoesNotContain("a.b@example.com", json, StringComparison.Ordinal);
        Assert.Contains("System.InvalidOperationException", json, StringComparison.Ordinal);
        Assert.Contains(nameof(Thrown), json, StringComparison.Ordinal);
    }

    private static InvalidOperationException Thrown(string message)
    {
        try
        {
            throw new InvalidOperationException(message);
        }
        catch (InvalidOperationException error)
        {
            return error;
        }
    }

    private static string FormatAsJson(Exception error)
    {
        var logEvent = new LogEvent(
            DateTimeOffset.UtcNow, LogEventLevel.Error, error, new MessageTemplateParser().Parse("échec"), []);
        using var writer = new StringWriter();
        new PersonalDataMaskingFormatter(new RenderedCompactJsonFormatter()).Format(logEvent, writer);
        return writer.ToString();
    }

    private static string Log(string template, params object[] values)
    {
        var sink = new LastEventSink();
        using var logger = new LoggerConfiguration()
            .Enrich.With<PersonalDataMaskingEnricher>()
            .WriteTo.Sink(sink)
            .CreateLogger();

        logger.Information(template, values);

        return sink.LastEvent!.RenderMessage(System.Globalization.CultureInfo.InvariantCulture);
    }

    private sealed class LastEventSink : ILogEventSink
    {
        public LogEvent? LastEvent { get; private set; }

        public void Emit(LogEvent logEvent) => LastEvent = logEvent;
    }
}