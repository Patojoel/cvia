namespace CvIa.Application.Sharing.Commands.SavePublicLink;

public sealed record SavePublicLinkResponse(Guid Id, string Token, bool ShowsPhone);