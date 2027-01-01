using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Commands.RemoveCatalogPosting;

/// <summary>UC-119 R14 : l'administrateur retire une annonce signalée.</summary>
public sealed record RemoveCatalogPostingCommand(Guid AdminId, Guid PostingId, string Reason) : ICommand<RemoveCatalogPostingResponse>;