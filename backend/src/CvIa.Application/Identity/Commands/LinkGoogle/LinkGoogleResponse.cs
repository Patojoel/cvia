namespace CvIa.Application.Identity.Commands.LinkGoogle;

/// <summary><paramref name="IsLinked"/> est faux si ce compte Google était déjà lié à ce compte.</summary>
public sealed record LinkGoogleResponse(Guid UserId, bool IsLinked);