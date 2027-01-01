using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.ReviewJobSourceTerms;

/// <summary>UC-119 R6 à R9 : ce que disent les conditions d'utilisation, lues par une personne.</summary>
public sealed record ReviewJobSourceTermsCommand(Guid AdminId, Guid SourceId, int Version, string Verdict, string? Note, string ReviewerName, DateOnly ReviewedOn)
    : ICommand<ReviewJobSourceTermsResponse>;