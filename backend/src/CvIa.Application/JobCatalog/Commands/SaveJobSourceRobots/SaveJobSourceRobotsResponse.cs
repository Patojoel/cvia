namespace CvIa.Application.JobCatalog.Commands.SaveJobSourceRobots;

/// <summary>La réponse de robots.txt pour l'adresse de la liste.</summary>
/// <param name="Verdict">allowed, forbidden ou unreachable.</param>
/// <param name="DelaySeconds">Le délai que le site demande entre deux pages, s'il en demande un.</param>
/// <param name="CheckedAt">Date de la lecture.</param>
public sealed record SaveJobSourceRobotsResponse(string Verdict, int? DelaySeconds, DateTimeOffset CheckedAt);