using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>UC-010 R5 : le compte est en cours de suppression ; la session est révoquée avant le refus.</summary>
public sealed class SessionClosedByDeletion()
    : UnauthenticatedError("ACCOUNT_DELETION_PENDING", "Ce compte est en cours de suppression."), IRecordedRefusal;