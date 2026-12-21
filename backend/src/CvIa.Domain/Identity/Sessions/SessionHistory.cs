namespace CvIa.Domain.Identity;

/// <summary>Ce que la base dit d'une session déjà écrite : terminée ou non, et ses deux derniers jetons (le plus récent d'abord).</summary>
public sealed record SessionHistory(bool IsEnded, IReadOnlyList<RefreshToken> LatestTokens);