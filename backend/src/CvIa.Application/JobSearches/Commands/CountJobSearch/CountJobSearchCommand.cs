using CvIa.Application.Shared;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches.Commands.CountJobSearch;

/// <summary>
/// UC-121 R1 : compter gratuitement. Une commande, car un compte à zéro est noté (UC-122 R5) ; elle n'écrit rien d'autre.
/// </summary>
public sealed record CountJobSearchCommand(Guid UserId, JobSearchQuery Query) : ICommand<JobSearchCountReadModel>;