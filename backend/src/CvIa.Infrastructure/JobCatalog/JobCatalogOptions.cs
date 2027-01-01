using System.ComponentModel.DataAnnotations;
using System.Net.Mail;

using CvIa.Domain.JobCatalog;

namespace CvIa.Infrastructure.JobCatalog;

internal sealed class JobCatalogOptions
{
    public const string SectionName = "JobCatalog";

    /// <summary>L'adresse que chaque site lit dans nos demandes. Vide : aucun site n'est lu.</summary>
    public string Contact { get; set; } = "";

    /// <summary>L'attente entre deux pages d'un site qui n'en demande pas.</summary>
    [Range(0, 60)]
    public int DefaultDelaySeconds { get; set; } = 5;

    /// <summary>Le fuseau des heures de nuit (UC-120 R1).</summary>
    [Required]
    public string TimeZone { get; set; } = "Africa/Douala";

    [Range(0, 23)]
    public int StartHour { get; set; }

    [Range(1, 23)]
    public int EndHour { get; set; } = 5;

    /// <summary>Les sites lus en même temps, la nuit.</summary>
    [Range(1, 16)]
    public int MaxParallelSites { get; set; } = 4;

    /// <summary>UC-120 R14 : les appels à l'IA d'une nuit, tous passages confondus.</summary>
    [Range(0, 10_000)]
    public int MaxAiReadingsPerNight { get; set; } = 300;

    /// <summary>UC-119 R12 : les sources actives qu'il faut à un pays pour être prêt.</summary>
    [Range(1, 1_000)]
    public int MinActiveSources { get; set; } = 5;

    /// <summary>UC-119 R12 : les annonces ouvertes qu'il lui faut.</summary>
    [Range(1, 1_000_000)]
    public int MinOpenPostings { get; set; } = 100;

    /// <summary>La durée totale d'une source dans une nuit.</summary>
    [Range(1, 600)]
    public int MaxSourceMinutes { get; set; } = 60;

    public NightSchedule Schedule() => new(TimeZoneInfo.FindSystemTimeZoneById(TimeZone), StartHour, EndHour);

    public static bool IsKnownZone(string zone) => TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _);

    /// <summary>La durée totale d'un essai : au-delà, il se termine avec ce qui a été lu.</summary>
    [Range(1, 3_600)]
    public int TrialMaxSeconds { get; set; } = 180;

    /// <summary>Essais sur 24 heures, pour tout le service : chacun lit un site et paie de l'IA.</summary>
    [Range(1, 10_000)]
    public int MaxTrialsPerDay { get; set; } = 100;

    /// <summary>Une adresse e-mail ou une page https, en ASCII sans espace ni parenthèse : elle part dans un en-tête.</summary>
    public static bool IsValidContact(string? contact) =>
        string.IsNullOrEmpty(contact)
        || (contact.Length <= 200
            && contact.All(c => c is > ' ' and < '\u007f' and not ('(' or ')' or '<' or '>' or '\\'))
            && (MailAddress.TryCreate(contact, out var mail) && mail.Address == contact
                || Uri.TryCreate(contact, UriKind.Absolute, out var page) && page.Scheme == Uri.UriSchemeHttps));
}