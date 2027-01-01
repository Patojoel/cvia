namespace CvIa.Domain.JobCatalog;

/// <summary>UC-120 R1 : les heures du passage de nuit, à l'heure du fuseau réglé. La nuit porte la date du jour qui commence.</summary>
public sealed record NightSchedule(TimeZoneInfo Zone, int StartHour, int EndHour)
{
    public DateOnly NightOf(DateTimeOffset now) => DateOnly.FromDateTime(Local(now));

    public bool IsOpen(DateTimeOffset now)
    {
        var hour = Local(now).Hour;
        return hour >= StartHour && hour < EndHour;
    }

    public DateTimeOffset EndsAt(DateTimeOffset now) => Instant(Local(now).Date.AddHours(EndHour));

    /// <summary>Le début du jour de cette nuit : de là se comptent les appels à l'IA.</summary>
    public DateTimeOffset StartOfDay(DateOnly night) => Instant(night.ToDateTime(TimeOnly.MinValue));

    private DateTime Local(DateTimeOffset now) => TimeZoneInfo.ConvertTime(now, Zone).DateTime;

    // Une heure sautée par le changement d'heure n'existe pas : la suivante la remplace.
    private DateTimeOffset Instant(DateTime local)
    {
        var wall = DateTime.SpecifyKind(Zone.IsInvalidTime(local) ? local.AddHours(1) : local, DateTimeKind.Unspecified);
        return new DateTimeOffset(wall, Zone.GetUtcOffset(wall)).ToUniversalTime();
    }
}