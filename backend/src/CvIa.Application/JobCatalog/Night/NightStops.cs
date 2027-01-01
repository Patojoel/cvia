using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Night;

/// <summary>Les raisons qui finissent la lecture d'une source pour la nuit.</summary>
public static class NightStops
{
    public const string SourceStopped = "source_stopped";
    public const string NightOver = "night_over";
    public const string Error = "error";
    public const string RobotsForbidden = "robots_forbidden";

    /// <summary>Un 401, 403 ou 451.</summary>
    public const string Blocked = PageOutcomes.Refused;

    /// <summary>Trop de pages refusées par un site qui répond pour les autres : la suite attend, il n'est pas écarté.</summary>
    public const string PagesRefused = "pages_refused";

    /// <summary>La durée d'une source est passée : ses pages restantes attendent, ce n'est pas une panne.</summary>
    public const string TimeLimit = "time_limit";

    /// <summary>Sa liste n'est pas arrivée à temps : une panne du site.</summary>
    public const string TooSlow = "too_slow";

    /// <summary>UC-120 R2 : le site refuse les robots.</summary>
    public static bool IsRefusal(string reason) => reason is RobotsForbidden or Blocked;

    public static string OutcomeOf(string reason) =>
        IsRefusal(reason) ? ReadingOutcomes.Refused
        : reason is SourceStopped or TimeLimit or NightOver or PagesRefused ? ReadingOutcomes.Cut
        : ReadingOutcomes.Failed;
}