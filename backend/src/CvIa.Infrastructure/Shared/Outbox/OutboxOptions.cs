using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Shared.Outbox;

/// <summary>Section <c>Outbox</c> : réglages du relais qui livre les événements d'intégration.</summary>
public sealed class OutboxOptions
{
    public const string SectionName = "Outbox";

    [Range(1, 3600)]
    public int PollIntervalSeconds { get; set; } = 2;

    [Range(1, 1000)]
    public int BatchSize { get; set; } = 20;

    [Range(1, 100)]
    public int MaxAttempts { get; set; } = 10;

    /// <summary>Durée pendant laquelle un message réservé n'est confié à personne d'autre.</summary>
    [Range(1, 3600)]
    public int LeaseSeconds { get; set; } = 60;

    [Range(1, 3650)]
    public int RetentionDays { get; set; } = 7;
}