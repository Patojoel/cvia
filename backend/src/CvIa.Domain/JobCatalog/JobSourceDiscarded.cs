using CvIa.Domain.Shared;

namespace CvIa.Domain.JobCatalog;

/// <summary>UC-119 R13 : une source est écartée, par une personne ou par la nuit : ses annonces partent avec elle.</summary>
public sealed record JobSourceDiscarded(Guid SourceId, string CountryCode, DateTimeOffset OccurredAt) : IDomainEvent;