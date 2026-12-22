namespace CvIa.Application.Identity.Commands.DeleteAccountWithGoogle;

/// <summary>La suppression demandée ; le compte est effacé à <paramref name="PurgeAfter"/> (UC-011).</summary>
public sealed record DeleteAccountWithGoogleResponse(Guid UserId, DateTimeOffset PurgeAfter);