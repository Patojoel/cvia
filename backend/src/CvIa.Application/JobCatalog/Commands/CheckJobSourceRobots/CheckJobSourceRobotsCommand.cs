using CvIa.Application.JobCatalog.Commands.SaveJobSourceRobots;
using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.CheckJobSourceRobots;

/// <summary>UC-119 R6 : faire lire robots.txt par le service.</summary>
public sealed record CheckJobSourceRobotsCommand(Guid AdminId, Guid SourceId) : ICommand<SaveJobSourceRobotsResponse>, ICommandInSteps;