using System.Globalization;

using CvIa.Domain.Admin;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.Domain.Shared;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog;

/// <summary>Comment lire la liste d'une source. <see cref="Revision"/> augmente quand l'adresse ou le mode change (UC-119 R11).</summary>
public sealed record SourceAccess(string? ListUrl, string? Mode, string? Platform, string? LinkFilter, string? RequestBody, int Revision);

/// <summary>Une source telle que la base la garde.</summary>
public sealed record JobSourceSnapshot(
    string CountryCode,
    string Name,
    string Category,
    SiteAddress Site,
    SourceAccess Access,
    Guid StepId,
    string Step,
    string? StepReason,
    Guid? StepRequestedBy,
    DateTimeOffset StepAt,
    SourceRobots? Robots,
    SourceTerms? Terms,
    bool IsSiteBlocked = false);

/// <summary>UC-119 : un site d'emploi d'un pays. Une source importée est toujours « à contrôler » (R5).</summary>
public sealed class JobSource : AggregateRoot
{
    public const int MaxNameLength = 200;
    public const int MaxCategoryLength = 100;
    public const int MaxPlatformLength = 50;
    public const int MaxLinkFilterLength = 500;
    public const int MaxRequestBodyLength = 4_000;
    public const int MaxReasonLength = 500;
    public const int MaxNoteLength = 1_000;
    public const int MaxReviewerNameLength = 100;

    public const string AccessChanged = "L'adresse ou le mode de lecture a changé.";
    public const string ReadingNowRefused = "La lecture est refusée (robots.txt, conditions ou site).";
    public const string SiteRefusesRobots = "Le site refuse les robots.";
    public const string BrokenReason = "Trois nuits de suite en échec.";

    /// <summary>UC-120 R13.</summary>
    public const int MaxFailedNights = 3;

    private JobSource(
        Guid id, Guid stepId, string countryCode, string name, string category, SiteAddress site, SourceAccess access, Guid? actorId,
        DateTimeOffset at)
        : base(id)
    {
        StepId = stepId;
        CountryCode = countryCode;
        Name = name;
        Category = category;
        Site = site;
        Access = access;
        Step = SourceSteps.ToCheck;
        StepRequestedBy = actorId;
        StepAt = at;
    }

    private JobSource(Guid id, int version, JobSourceSnapshot snapshot)
        : base(id, version)
    {
        CountryCode = snapshot.CountryCode;
        Name = snapshot.Name;
        Category = snapshot.Category;
        Site = snapshot.Site;
        Access = snapshot.Access;
        StepId = snapshot.StepId;
        Step = snapshot.Step;
        StepReason = snapshot.StepReason;
        StepRequestedBy = snapshot.StepRequestedBy;
        StepAt = snapshot.StepAt;
        Robots = snapshot.Robots;
        Terms = snapshot.Terms;
        IsSiteBlocked = snapshot.IsSiteBlocked;
    }

    public string CountryCode { get; }

    public string Name { get; }

    public string Category { get; }

    public SiteAddress Site { get; }

    public SourceAccess Access { get; private set; }

    public Guid StepId { get; private set; }

    public string Step { get; private set; }

    public string? StepReason { get; private set; }

    public SourceRobots? Robots { get; private set; }

    public SourceTerms? Terms { get; private set; }

    /// <summary>Le site a refusé la lecture de la révision en cours (UC-119 R7).</summary>
    public bool IsSiteBlocked { get; private set; }

    public SourceReadiness Readiness => SourceReadiness.Of(Access.ListUrl, Access.Mode, Robots, Terms?.Verdict, IsSiteBlocked);

    /// <summary><c>null</c> : le service ou l'exploitant.</summary>
    public Guid? StepRequestedBy { get; private set; }

    public DateTimeOffset StepAt { get; private set; }

    public static JobSource Restore(Guid id, int version, JobSourceSnapshot snapshot) => new(id, version, snapshot);

    /// <summary>Change l'accès. Une autre adresse ou un autre mode est une autre révision (R11).</summary>
    /// <returns><c>false</c> si rien ne change.</returns>
    public bool ChangeAccess(
        string? listUrl, string? mode, string? platform, string? linkFilter, string? requestBody, Guid stepId, Guid? actorId, DateTimeOffset at)
    {
        var wanted = new SourceAccess(
            ListAddress(listUrl),
            Mode(mode),
            Setting(platform, MaxPlatformLength),
            Setting(linkFilter, MaxLinkFilterLength),
            Setting(requestBody, MaxRequestBodyLength),
            Access.Revision);
        if (wanted == Access)
        {
            return false;
        }

        var isOtherAddress = wanted.ListUrl != Access.ListUrl;
        // Ce qui change ce qui est lu : l'adresse, le mode, le logiciel et le corps envoyé. Le filtre ne fait que garder moins de liens.
        var isOtherReading = isOtherAddress
            || wanted.Mode != Access.Mode
            || wanted.Platform != Access.Platform
            || wanted.RequestBody != Access.RequestBody;
        List<AuditedChange> changes = [];
        if (isOtherAddress)
        {
            // La suite de l'adresse peut porter une clé : elle ne va pas au journal.
            changes.Add(new AuditedChange("listUrl", Journaled(PathOnly(Access.ListUrl)), Journaled(PathOnly(wanted.ListUrl))));
        }

        Compare(changes, "mode", Access.Mode, wanted.Mode);
        Compare(changes, "platform", Access.Platform, wanted.Platform);
        CompareWithoutContent(changes, "linkFilter", Access.LinkFilter, wanted.LinkFilter);
        CompareWithoutContent(changes, "requestBody", Access.RequestBody, wanted.RequestBody);
        var isOtherHost = ReadHost(Access.ListUrl) != ReadHost(wanted.ListUrl);
        Access = wanted with { Revision = isOtherReading ? Access.Revision + 1 : Access.Revision };
        if (isOtherAddress)
        {
            Robots = null;
        }

        // Des conditions lues pour un site n'autorisent pas la lecture d'un autre ; un refus, lui, reste.
        if (isOtherHost && Terms?.Verdict is TermsVerdicts.Silent or TermsVerdicts.Allowed)
        {
            Compare(changes, "terms", Terms.Verdict, null);
            Terms = null;
        }

        IsSiteBlocked &= !isOtherReading;
        Record(new JobSourceChanged(Id, actorId, changes, at));
        if (isOtherReading)
        {
            CheckAgain(AccessChanged, stepId, actorId, at);
        }

        return true;
    }

    /// <summary>Note les conditions d'utilisation lues par une personne (R6).</summary>
    /// <returns><c>false</c> si rien ne change.</returns>
    public bool ReviewTerms(
        string verdict, string? note, string? reviewerName, DateOnly reviewedOn, Guid stepId, Guid? actorId, DateTimeOffset at)
    {
        var text = SourceText.Clean(note, MaxNoteLength + 1) ?? "";
        var reader = SourceText.Clean(reviewerName, MaxReviewerNameLength + 1);
        // Un jour d'avance au plus : il est déjà demain à Douala quand il est encore hier en temps universel.
        if (!TermsVerdicts.All.Contains(verdict)
            || text.Length > MaxNoteLength
            || reader is null || reader.Length > MaxReviewerNameLength
            || reviewedOn > DateOnly.FromDateTime(at.UtcDateTime).AddDays(1))
        {
            throw new JobSourceTermsInvalid();
        }

        var wanted = new SourceTerms(verdict, text, reader, reviewedOn);
        if (wanted == Terms)
        {
            return false;
        }

        // Lever un refus écrit dans les conditions dit pourquoi.
        if (Terms?.Verdict is TermsVerdicts.Forbidden or TermsVerdicts.LinkRequired
            && verdict is TermsVerdicts.Silent or TermsVerdicts.Allowed
            && text.Length == 0)
        {
            throw new JobSourceReasonRequired();
        }

        List<AuditedChange> changes = [];
        Compare(changes, "terms", Terms?.Verdict, wanted.Verdict);
        Compare(changes, "reviewedOn", Day(Terms?.ReviewedOn), Day(wanted.ReviewedOn));
        if (Terms is not null)
        {
            CompareWithoutContent(changes, "reviewer", Terms.ReviewerName, wanted.ReviewerName);
            CompareWithoutContent(changes, "note", Terms.Note, wanted.Note);
        }

        Terms = wanted;
        Record(new JobSourceChanged(Id, actorId, changes, at));
        CheckAgainIfRefused(stepId, actorId, at);
        return true;
    }

    /// <summary>Garde le verdict robots.txt de l'adresse lue. La date change toujours, le journal seulement si la réponse change.</summary>
    public void RecordRobots(string checkedUrl, RobotsCheck check, Guid stepId, Guid? actorId, DateTimeOffset at)
    {
        if (checkedUrl != Access.ListUrl)
        {
            throw new ConcurrencyConflictError();
        }

        List<AuditedChange> changes = [];
        Compare(changes, "robots", Robots?.Verdict, check.Verdict);
        Compare(changes, "crawlDelay", Seconds(Robots?.DelaySeconds), Seconds(check.DelaySeconds));
        Robots = new SourceRobots(checkedUrl, check.Verdict, check.DelaySeconds, at);
        if (changes.Count > 0)
        {
            Record(new JobSourceChanged(Id, actorId, changes, at));
        }

        CheckAgainIfRefused(stepId, actorId, at);
    }

    /// <summary>
    /// UC-119 R11 : une source dont le contrôle est complet, sans refus, et essayée avec succès sur cette révision devient active. Elle
    /// sera lue dès la nuit suivante.
    /// </summary>
    /// <returns><c>false</c> si elle l'est déjà.</returns>
    public bool Activate(bool hasSuccessfulTrial, Guid stepId, Guid? actorId, DateTimeOffset at)
    {
        if (Step == SourceSteps.Active)
        {
            return false;
        }

        if (Step == SourceSteps.Discarded)
        {
            throw new JobSourceStepRefused();
        }

        var readiness = Readiness;
        if (readiness.Refusals.Count > 0)
        {
            throw new JobSourceReadingRefused();
        }

        if (readiness.Missing.Count > 0 || !hasSuccessfulTrial)
        {
            throw new JobSourceNotReady();
        }

        ChangeStep(SourceSteps.Active, null, stepId, actorId, at);
        return true;
    }

    /// <summary>UC-119 R13 : couper la lecture d'une source active ou en panne.</summary>
    /// <returns><c>false</c> si elle est déjà arrêtée.</returns>
    public bool Stop(string? reason, Guid stepId, Guid? actorId, DateTimeOffset at)
    {
        if (Step == SourceSteps.Stopped)
        {
            return false;
        }

        if (Step is not (SourceSteps.Active or SourceSteps.Broken))
        {
            throw new JobSourceStepRefused();
        }

        ChangeStep(SourceSteps.Stopped, SourceText.Clean(reason, MaxReasonLength), stepId, actorId, at);
        return true;
    }

    /// <summary>Écarte la source, de n'importe quelle étape (R7).</summary>
    /// <returns><c>false</c> si elle l'est déjà.</returns>
    public bool Discard(string? reason, Guid stepId, Guid? actorId, DateTimeOffset at)
    {
        if (Step == SourceSteps.Discarded)
        {
            return false;
        }

        ChangeStep(SourceSteps.Discarded, Required(reason), stepId, actorId, at);
        Record(new JobSourceDiscarded(Id, CountryCode, at));
        return true;
    }

    /// <summary>
    /// UC-120 R2 : la nuit peut lire la source tant qu'elle est active, contrôlée sans manque ni refus, et sur la révision commencée.
    /// </summary>
    public bool CanBeReadAtNight(int revision) =>
        Step == SourceSteps.Active && Access.Revision == revision && Readiness is { Missing.Count: 0, Refusals.Count: 0 };

    /// <summary>
    /// UC-120 R2 : le site refuse les robots. Le service écarte la source et garde le refus : ce n'est pas une action d'administrateur.
    /// </summary>
    public bool DiscardByRefusal(bool isRobots, Guid stepId, DateTimeOffset at)
    {
        if (Step == SourceSteps.Discarded)
        {
            return false;
        }

        (Step, StepReason, StepId, StepRequestedBy, StepAt) = (SourceSteps.Discarded, SiteRefusesRobots, stepId, null, at);
        if (isRobots && Access.ListUrl is { } listUrl)
        {
            Robots = new SourceRobots(listUrl, RobotsVerdicts.Forbidden, Robots?.DelaySeconds, at);
        }
        else
        {
            IsSiteBlocked = true;
        }

        Record(new JobSourceDiscarded(Id, CountryCode, at));
        return true;
    }

    /// <summary>UC-120 R13 : après trois nuits de suite en échec, la source n'est plus lue.</summary>
    public bool MarkBroken(int failedNights, Guid stepId, DateTimeOffset at)
    {
        if (Step != SourceSteps.Active || failedNights < MaxFailedNights)
        {
            return false;
        }

        (Step, StepReason, StepId, StepRequestedBy, StepAt) = (SourceSteps.Broken, BrokenReason, stepId, null, at);
        return true;
    }

    /// <summary>Remet une source écartée à contrôler : seul un accord écrit du site le permet (R7).</summary>
    /// <returns><c>false</c> si elle est déjà à contrôler.</returns>
    public bool Reopen(string? writtenAgreement, Guid stepId, Guid? actorId, DateTimeOffset at)
    {
        if (Step == SourceSteps.ToCheck)
        {
            return false;
        }

        if (Step != SourceSteps.Discarded)
        {
            throw new JobSourceStepRefused();
        }

        ChangeStep(SourceSteps.ToCheck, Required(writtenAgreement), stepId, actorId, at);
        // robots.txt et l'essai sont à refaire.
        Access = Access with { Revision = Access.Revision + 1 };
        Robots = null;
        IsSiteBlocked = false;
        return true;
    }

    /// <summary>UC-119 R7, UC-120 R2 : le site a refusé la liste ou une page d'annonce.</summary>
    public void RefuseBySite(Guid stepId, Guid? actorId, DateTimeOffset at)
    {
        if (!IsSiteBlocked)
        {
            IsSiteBlocked = true;
            Record(new JobSourceChanged(Id, actorId, [new AuditedChange("siteReading", null, SourceReadiness.SiteBlocked)], at));
        }

        CheckAgainIfRefused(stepId, actorId, at);
    }

    // Une source active qui ne l'est plus de droit ne doit pas être lue la nuit suivante.
    private void CheckAgain(string reason, Guid stepId, Guid? actorId, DateTimeOffset at)
    {
        if (Step == SourceSteps.Active)
        {
            ChangeStep(SourceSteps.ToCheck, reason, stepId, actorId, at);
        }
    }

    private void CheckAgainIfRefused(Guid stepId, Guid? actorId, DateTimeOffset at)
    {
        if (Readiness.Refusals.Count > 0)
        {
            CheckAgain(ReadingNowRefused, stepId, actorId, at);
        }
    }

    private static string Required(string? reason) =>
        SourceText.Clean(reason, MaxReasonLength) ?? throw new JobSourceReasonRequired();

    private void ChangeStep(string step, string? reason, Guid stepId, Guid? actorId, DateTimeOffset at)
    {
        Record(new JobSourceStepChanged(Id, actorId, Step, step, reason, at));
        (Step, StepReason, StepId, StepRequestedBy, StepAt) = (step, reason, stepId, actorId, at);
    }

    // Les redirections et robots.txt sont gardés par le client web ; ici, seulement la forme d'une page publique.
    private static string? ListAddress(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return SiteAddress.TryParse(text)?.Url ?? throw new JobSourceLinkInvalid();
    }

    private static string? Mode(string? mode) =>
        string.IsNullOrWhiteSpace(mode) ? null : SourceModes.All.Contains(mode) ? mode : throw new JobSourceAccessInvalid();

    private static string? Setting(string? text, int maxLength) =>
        SourceText.Clean(text, maxLength + 1) is not { } clean ? null
        : clean.Length <= maxLength ? clean
        : throw new JobSourceAccessInvalid();

    private static void Compare(List<AuditedChange> changes, string field, string? before, string? after)
    {
        if (before != after)
        {
            changes.Add(new AuditedChange(field, Journaled(before), Journaled(after)));
        }
    }

    // Un texte long ou le nom d'une personne : le journal dit seulement qu'il a changé.
    private static void CompareWithoutContent(List<AuditedChange> changes, string field, string? before, string? after)
    {
        if (before != after)
        {
            changes.Add(new AuditedChange(field, null, "changed"));
        }
    }

    // L'hôte lu, sans « www » ; sans adresse de liste, celui du site.
    private string ReadHost(string? listUrl)
    {
        var host = new Uri(listUrl ?? Site.Url).Host;
        return host.StartsWith("www.", StringComparison.Ordinal) ? host[4..] : host;
    }

    private static string? PathOnly(string? url) => url?.Split('?', '#')[0];

    private static string? Journaled(string? value) =>
        value is { Length: > AdminAuditEntry.MaxValueLength } ? value[..AdminAuditEntry.MaxValueLength] : value;

    private static string? Day(DateOnly? day) => day?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? Seconds(int? seconds) => seconds?.ToString(CultureInfo.InvariantCulture);

    internal static JobSource Import(
        Guid id, Guid stepId, string countryCode, SiteAddress site, SourceListRow row, Guid? actorId, DateTimeOffset at)
    {
        var mode = SourceModes.All.Contains(row.Mode) ? row.Mode : null;
        var access = new SourceAccess(
            SiteAddress.TryParse(row.ListUrl)?.Url,
            mode,
            Whole(row.Platform, MaxPlatformLength),
            Whole(row.LinkFilter, MaxLinkFilterLength),
            Whole(row.RequestBody, MaxRequestBodyLength),
            Revision: 1);
        return new JobSource(
            id,
            stepId,
            countryCode,
            SourceText.Clean(row.Name, MaxNameLength) ?? SourceText.Clean(new Uri(site.Url).Host, MaxNameLength)!,
            SourceText.Clean(row.Category, MaxCategoryLength) ?? "",
            site,
            access,
            actorId,
            at);
    }

    // Un réglage de lecture coupé en deux ne vaut rien : trop long, il est laissé de côté.
    private static string? Whole(string? text, int maxLength) =>
        text?.Length <= maxLength ? SourceText.Clean(text, maxLength) : null;
}