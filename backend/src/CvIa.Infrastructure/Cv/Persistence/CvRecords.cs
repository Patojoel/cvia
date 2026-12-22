namespace CvIa.Infrastructure.Cv.Persistence;

/// <summary>Le CV global d'un compte (R1 : <c>user_id</c> unique). <c>content</c> : le document en jsonb, au format <c>schema_version</c>.</summary>
internal sealed class GlobalCvRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Content { get; set; } = "";
    public int SchemaVersion { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>UC-031 : le brouillon du parcours guidé, un par compte.</summary>
internal sealed class CvDraftRecord
{
    public Guid UserId { get; set; }
    public string Content { get; set; } = "";
    public string Step { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
}

/// <summary>UC-034 : ce qu'un import a lu, inséré une fois (son id est celui de la tâche).</summary>
internal sealed class CvImportRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Content { get; set; } = "";
    public int SchemaVersion { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
/// <summary>UC-047 : les propositions d'une amélioration (son id est celui de la tâche). <c>sections</c> : codes séparés par des virgules.</summary>
internal sealed class CvImprovementRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Sections { get; set; } = "";
    public string Content { get; set; } = "";
    public int SchemaVersion { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}