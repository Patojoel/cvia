using System.Globalization;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Des lignes posées en SQL pour les lectures d'administration.</summary>
internal static class AdminData
{
    /// <summary>Un appel au modèle ; les valeurs viennent du test, jamais d'un client.</summary>
    public static Task AiCall(
        this AdminApi api, string calledAt, string action = "cv.letter", long? cost = 1000, string outcome = "succeeded",
        Guid? job = null, string model = "model-a", string version = "cv-assistant/v8", string country = "CM", string language = "fr")
    {
        var call = Guid.CreateVersion7();
        var jobId = job is { } id ? $"'{id}'" : "NULL";
        var amount = cost?.ToString(CultureInfo.InvariantCulture) ?? "NULL";
        return api.Execute($"""
            INSERT INTO ai_calls (id, user_id, job_id, country_code, ui_language, action, called_at)
            VALUES ('{call}', NULL, {jobId}, '{country}', '{language}', '{action}', '{calledAt}');
            INSERT INTO ai_call_results (call_id, model, prompt_version, outcome, cost_usd_micros)
            VALUES ('{call}', '{model}', '{version}', '{outcome}', {amount})
            """);
    }

    /// <summary>Un paiement d'un pack du seed, confirmé à la date donnée.</summary>
    public static Task ConfirmedPayment(this AdminApi api, Guid userId, string confirmedAt, long amountMinor = 2500)
    {
        var payment = Guid.CreateVersion7();
        var state = Guid.CreateVersion7();
        return api.Execute($"""
            INSERT INTO payments (id, user_id, pack_id, credits, amount_minor, currency, version)
            VALUES ('{payment}', '{userId}', '0193f2c0-0000-7000-8000-000000000002', 30, {amountMinor}, 'XAF', 1);
            INSERT INTO payment_states (id, user_id, payment_id, step, requested_at)
            VALUES ('{state}', '{userId}', '{payment}', 'paid', '{confirmedAt}');
            INSERT INTO payment_completed_steps (state_id, user_id, payment_id, step, outcome, completed_by, completed_at)
            VALUES ('{state}', '{userId}', '{payment}', 'paid', 'confirmed', 'provider:simulator', '{confirmedAt}')
            """);
    }
}