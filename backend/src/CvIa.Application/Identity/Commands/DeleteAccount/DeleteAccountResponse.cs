namespace CvIa.Application.Identity.Commands.DeleteAccount;

/// <summary>La suppression demandée ; le compte est effacé à <paramref name="PurgeAfter"/> (UC-011).</summary>
public sealed record DeleteAccountResponse(Guid UserId, DateTimeOffset PurgeAfter);