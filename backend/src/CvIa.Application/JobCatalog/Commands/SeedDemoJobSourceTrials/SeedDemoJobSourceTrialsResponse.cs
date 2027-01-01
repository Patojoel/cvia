namespace CvIa.Application.JobCatalog.Commands.SeedDemoJobSourceTrials;

/// <summary><paramref name="HasAdmin"/> faux : aucun compte administrateur, donc aucun essai posé.</summary>
public sealed record SeedDemoJobSourceTrialsResponse(int Trials, bool HasAdmin);