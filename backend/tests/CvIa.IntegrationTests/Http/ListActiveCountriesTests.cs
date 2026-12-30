using System.Net;
using System.Text.Json;

using CvIa.IntegrationTests.Infrastructure;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

public sealed class ListActiveCountriesTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Anyone_sees_Cameroon_with_the_SMS_channel_and_no_other_country()
    {
        var (status, countries) = await GetCountries(postgres, activate: null);

        Assert.Equal(HttpStatusCode.OK, status);
        var cameroon = Assert.Single(countries.EnumerateArray());
        Assert.Equal("CM", cameroon.GetProperty("code").GetString());
        Assert.Equal("+237", cameroon.GetProperty("dialCode").GetString());
        Assert.Equal(9, cameroon.GetProperty("nationalNumberLength").GetInt32());
        Assert.Equal(["whatsapp"], cameroon.GetProperty("otpChannels").EnumerateArray().Select(c => c.GetString()));
        Assert.Equal("fr", cameroon.GetProperty("defaultLanguage").GetString());
    }

    [Fact]
    public async Task A_country_switched_on_in_the_database_appears_in_alphabetical_order_of_its_code()
    {
        var (_, countries) = await GetCountries(postgres, activate: "CI");

        Assert.Equal(["CI", "CM"], countries.EnumerateArray().Select(c => c.GetProperty("code").GetString()));
        Assert.Equal("+225", countries[0].GetProperty("dialCode").GetString());
    }

    [Fact]
    public async Task A_country_switched_off_in_the_database_disappears()
    {
        var (_, countries) = await GetCountries(postgres, activate: null, deactivate: "CM");

        Assert.Equal(0, countries.GetArrayLength());
    }

    private static async Task<(HttpStatusCode Status, JsonElement Countries)> GetCountries(
        PostgresFixture postgres, string? activate, string? deactivate = null)
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        await SetActive(connectionString, activate, true);
        await SetActive(connectionString, deactivate, false);

        await using var factory = new CvIaApiFactory(connectionString);
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/v1/countries", UriKind.Relative), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return (response.StatusCode, JsonDocument.Parse(body).RootElement.Clone());
    }

    private static async Task SetActive(string connectionString, string? code, bool active)
    {
        if (code is null)
        {
            return;
        }

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("UPDATE countries SET is_active = @active WHERE code = @code", connection);
        command.Parameters.AddWithValue("active", active);
        command.Parameters.AddWithValue("code", code);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}