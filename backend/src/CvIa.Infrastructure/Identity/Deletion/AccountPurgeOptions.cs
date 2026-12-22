using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Identity.Deletion;

/// <summary>La tâche qui efface les comptes supprimés (UC-011), section <c>Identity:Purge</c>.</summary>
internal sealed class AccountPurgeOptions
{
    public const string SectionName = "Identity:Purge";

    /// <summary>Délai entre deux tours.</summary>
    [Range(1, 1440)]
    public int IntervalMinutes { get; set; } = 60;

    /// <summary>Comptes effacés au plus par tour ; le reste attend le tour suivant.</summary>
    [Range(1, 10_000)]
    public int BatchSize { get; set; } = 100;
}