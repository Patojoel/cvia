namespace CvIa.Application.JobSearches.Commands.RequestElsewhereSearch;

/// <summary>La recherche ailleurs est partie.</summary>
/// <param name="JobId">La tâche.</param>
/// <param name="ReservedCredits">Le prix maximum, réservé ; ce qui n'est pas trouvé est rendu.</param>
public sealed record RequestElsewhereSearchResponse(Guid JobId, int ReservedCredits);