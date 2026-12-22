namespace CvIa.Application.Identity.Commands.PurgeDeletedAccount;

/// <summary><paramref name="IsPurged"/> est faux si le compte n'existe plus, ou si son délai n'est pas écoulé.</summary>
public sealed record PurgeDeletedAccountResponse(Guid UserId, bool IsPurged);