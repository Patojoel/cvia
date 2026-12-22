namespace CvIa.Application.Ai.Queries.GetMyAiJob;

/// <summary>Une tâche IA du compte et son statut déduit.</summary>
/// <param name="Id">Identifiant de la tâche (et de son résultat, pour un import).</param>
/// <param name="Kind">cv.import ou cv.compose.</param>
/// <param name="Status">pending, succeeded ou failed.</param>
/// <param name="ErrorCode">Code de l'échec (ex. GLOBAL_CV_EXISTS, AI_UNAVAILABLE), seulement si failed.</param>
public sealed record AiJobReadModel(Guid Id, string Kind, string Status, string? ErrorCode);