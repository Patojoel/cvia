using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Billing.Credits;

/// <summary>La tâche d'échéance des crédits offerts (UC-024), section <c>Billing:Expiry</c>.</summary>
internal sealed class CreditExpiryOptions
{
    public const string SectionName = "Billing:Expiry";

    /// <summary>Délai entre deux tours.</summary>
    [Range(1, 1440)]
    public int IntervalMinutes { get; set; } = 60;

    /// <summary>Lots traités au plus par tour ; le reste attend le tour suivant.</summary>
    [Range(1, 10_000)]
    public int BatchSize { get; set; } = 200;
}