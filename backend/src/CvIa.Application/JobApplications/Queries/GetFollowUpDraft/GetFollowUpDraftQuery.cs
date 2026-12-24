using CvIa.Application.Shared;

namespace CvIa.Application.JobApplications.Queries.GetFollowUpDraft;

/// <summary>UC-092 R2 : la relance proposée, au même destinataire et par le même canal que le dernier envoi.</summary>
public sealed record GetFollowUpDraftQuery(Guid UserId, Guid ApplicationId) : IQuery<ApplicationDraftReadModel>;