using System.Collections.Concurrent;

using CvIa.Domain.Identity;

using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.Identity.Providers;

/// <summary>UC-111 R4 : les alertes vont au journal, chacune une fois par heure au plus et par pays, sinon chaque demande en écrirait une.</summary>
internal sealed partial class LogOtpBudgetAlerts(ILogger<LogOtpBudgetAlerts> logger, TimeProvider clock) : IOtpBudgetAlerts
{
    private static readonly TimeSpan Quiet = TimeSpan.FromHours(1);

    private readonly ConcurrentDictionary<(string Country, string Alert), DateTimeOffset> _loggedAt = new();

    public void BudgetHalfUsed(string countryCode)
    {
        if (IsDue(countryCode, nameof(BudgetHalfUsed)))
        {
            LogHalfUsed(logger, countryCode);
        }
    }

    public void BudgetReached(string countryCode)
    {
        if (IsDue(countryCode, nameof(BudgetReached)))
        {
            LogReached(logger, countryCode);
        }
    }

    public void OrdinaryRequestsRefused(string countryCode)
    {
        if (IsDue(countryCode, nameof(OrdinaryRequestsRefused)))
        {
            LogOrdinaryRefused(logger, countryCode);
        }
    }

    private bool IsDue(string country, string alert)
    {
        var now = clock.GetUtcNow();
        return _loggedAt.TryGetValue((country, alert), out var last)
            ? now - last >= Quiet && _loggedAt.TryUpdate((country, alert), now, last)
            : _loggedAt.TryAdd((country, alert), now);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Codes : la moitié du budget d'envoi sur 24 heures est utilisée, pays {Country}")]
    private static partial void LogHalfUsed(ILogger logger, string country);

    [LoggerMessage(Level = LogLevel.Error, Message = "Codes : budget d'envoi sur 24 heures atteint, pays {Country}")]
    private static partial void LogReached(ILogger logger, string country);

    [LoggerMessage(Level = LogLevel.Error, Message = "Codes : demandes ordinaires refusées, seule la réserve du budget reste, pays {Country}")]
    private static partial void LogOrdinaryRefused(ILogger logger, string country);
}