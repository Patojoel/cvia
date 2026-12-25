using CvIa.Application.Shared;

namespace CvIa.Application.Sharing.Commands.ClosePublicLink;

/// <summary>UC-100 R2 : fermer un lien public.</summary>
public sealed record ClosePublicLinkCommand(Guid UserId, Guid LinkId) : ICommand<ClosePublicLinkResponse>;