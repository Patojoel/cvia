using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.SaveJobSourceRobots;

/// <summary>UC-119 R6 : garder la réponse de robots.txt, lue hors de toute transaction.</summary>
public sealed record SaveJobSourceRobotsCommand(Guid AdminId, Guid SourceId, string CheckedUrl, string Verdict, int? DelaySeconds)
    : ICommand<SaveJobSourceRobotsResponse>, IRetriedOnConcurrencyConflict;