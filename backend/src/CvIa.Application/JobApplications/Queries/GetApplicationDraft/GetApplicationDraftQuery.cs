using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Queries.GetApplicationDraft;

/// <summary>UC-090 R4 : le message proposé pour cette offre et ce CV (le CV global sans <paramref name="TailoredCvId"/>).</summary>
public sealed record GetApplicationDraftQuery(Guid UserId, Guid OfferId, Guid? TailoredCvId) : IQuery<ApplicationDraftReadModel>;