namespace CvIa.Domain.Cv;

/// <summary>UC-093 : les réponses proposées pour un métier, à toucher au lieu de les écrire.</summary>
public sealed record JobChoices(IReadOnlyList<string> Tasks, IReadOnlyList<string> Skills, IReadOnlyList<string> Degrees)
{
    public static JobChoices None { get; } = new([], [], []);

    public bool IsEmpty => Tasks.Count == 0 && Skills.Count == 0 && Degrees.Count == 0;
}

/// <summary>Un métier dans un pays et une langue. <see cref="Key"/> : le même texte en minuscules, la clé sous laquelle sa réponse est rangée.</summary>
public sealed record JobChoicesSubject(string CountryCode, string Language, string Title, string Key);

/// <summary>Les propositions gardées pour tous les candidats (R5), 90 jours.</summary>
public interface IJobChoicesRepository
{
    /// <summary>Les propositions encore valables (<see cref="JobChoicesRules.KeptFor"/>), ou <c>null</c>.</summary>
    Task<JobChoices?> Find(JobChoicesSubject subject, CancellationToken cancellationToken);

    /// <summary>Les garde pour les suivants, à la place des anciennes, et efface celles qui ont dépassé leur durée.</summary>
    Task Keep(JobChoicesSubject subject, JobChoices choices, CancellationToken cancellationToken);
}