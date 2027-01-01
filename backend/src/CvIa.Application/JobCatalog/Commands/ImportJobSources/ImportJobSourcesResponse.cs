namespace CvIa.Application.JobCatalog.Commands.ImportJobSources;

/// <summary>Ce que l'import a fait de la liste (UC-119 R3).</summary>
/// <param name="Added">Sources ajoutées, à contrôler.</param>
/// <param name="Known">Lignes dont le site est déjà connu, ou répété dans le fichier.</param>
/// <param name="WithoutAddress">Lignes sans adresse valable.</param>
public sealed record ImportJobSourcesResponse(int Added, int Known, int WithoutAddress);