using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>Section <c>Billing:Payments</c> : fournisseurs branchés et relance de l'état des paiements sans réponse (UC-023 R8, R11).</summary>
internal sealed class PaymentOptions
{
    public const string SectionName = "Billing:Payments";

    /// <summary>Branche le simulateur. Refusé hors Development et Test.</summary>
    public bool EnableSimulator { get; init; }

    /// <summary>Secret HMAC des webhooks du simulateur. Absent : tout webhook est refusé.</summary>
    public string? SimulatorWebhookSecret { get; init; }

    /// <summary>Le simulateur répond au bout de ce délai.</summary>
    [Range(0, 600)]
    public int SimulatorApproveAfterSeconds { get; init; } = 5;

    /// <summary>Pause entre deux tours de relance.</summary>
    [Range(1, 3600)]
    public int PollIntervalSeconds { get; init; } = 15;

    /// <summary>Un paiement n'est relancé qu'après ce délai : le webhook a sa chance d'abord.</summary>
    [Range(0, 3600)]
    public int PollAfterSeconds { get; init; } = 30;

    /// <summary>Au-delà, on cesse de redemander l'état.</summary>
    [Range(1, 168)]
    public int PollWindowHours { get; init; } = 24;

    /// <summary>Pause entre deux relectures des paiements refusés : l'argent a pu être pris malgré le refus.</summary>
    [Range(1, 1440)]
    public int RefusedPollIntervalMinutes { get; init; } = 10;

    /// <summary>L'agrégateur réel.</summary>
    public NotchPayOptions NotchPay { get; init; } = new();

    [Range(1, 500)]
    public int PollBatchSize { get; init; } = 20;
}