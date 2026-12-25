namespace CvIa.Infrastructure.JobApplications.Persistence;

/// <summary>Une candidature ; <c>tailored_cv_id</c> vide : le CV global.</summary>
internal sealed class JobApplicationRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid OfferId { get; set; }
    public Guid? TailoredCvId { get; set; }
    public string Note { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>
/// Un envoi (le premier, puis les relances). Il part avec sa candidature ; celui qu'une offre supprimée laisse sans candidature est effacé par
/// <see cref="ExpiredContactsPurger"/>.
/// </summary>
internal sealed class JobApplicationSendRecord
{
    public Guid Id { get; set; }
    public Guid? ApplicationId { get; set; }
    public Guid UserId { get; set; }
    public string Channel { get; set; } = "";
    public string Recipient { get; set; } = "";
    public DateTimeOffset SentAt { get; set; }
}

/// <summary>Le message d'un envoi (1-1), inséré avec lui.</summary>
internal sealed class JobApplicationMessageRecord
{
    public Guid SendId { get; set; }
    public Guid UserId { get; set; }
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
}

/// <summary>Une étape notée par le candidat ; ajoutée, jamais modifiée. La dernière fait foi.</summary>
internal sealed class JobApplicationStepRecord
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public Guid UserId { get; set; }
    public string Step { get; set; } = "";
    public DateTimeOffset? OccursAt { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}