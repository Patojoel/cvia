using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Notifications.Daily;

/// <summary>Le tour du jour (UC-103, UC-104), section <c>Notifications</c>.</summary>
internal sealed class DailyNoticeOptions
{
    public const string SectionName = "Notifications";

    /// <summary>Personne n'est prévenu la nuit : de 6 h à 18 h UTC, soit de 7 h à 19 h au Cameroun.</summary>
    [Range(0, 23)]
    public int SendFromUtcHour { get; set; } = 6;

    [Range(1, 24)]
    public int SendUntilUtcHour { get; set; } = 18;

    [Range(1, 1440)]
    public int IntervalMinutes { get; set; } = 15;

    /// <summary>Comptes traités au plus par tour ; les autres attendent le suivant.</summary>
    [Range(1, 10_000)]
    public int BatchSize { get; set; } = 100;

    /// <summary>Un compte qui n'est pas revenu depuis ce délai ne coûte plus de recherche et ne reçoit plus rien.</summary>
    [Range(1, 365)]
    public int ActiveDays { get; set; } = 30;
}