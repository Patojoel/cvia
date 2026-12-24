namespace CvIa.Domain.Shared;

/// <summary>Une valeur avant et après, déjà mise en texte invariant (<c>2500</c>, <c>fr</c>, <c>true</c>).</summary>
public sealed record AuditedChange(string Field, string? Before, string? After);