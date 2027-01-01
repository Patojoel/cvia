using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.AssessCountry;

/// <summary>UC-119 R12.</summary>
public sealed record AssessCountryCommand(string CountryCode, DateOnly Today) : ICommand<AssessCountryResponse>;