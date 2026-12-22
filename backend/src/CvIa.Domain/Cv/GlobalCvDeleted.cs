using CvIa.Domain.Shared;

namespace CvIa.Domain.Cv;

/// <summary>UC-037 : le candidat a supprimé son CV global. <c>Documents</c> y oublie la mise en page choisie pour ce CV.</summary>
public sealed record GlobalCvDeleted(Guid GlobalCvId, Guid UserId, DateTimeOffset OccurredAt) : IIntegrationEvent
{
    public const string EventType = "cv.global_cv_deleted";

    public string Type => EventType;
}