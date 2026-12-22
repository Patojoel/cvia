namespace CvIa.Application.Identity.Queries.GetAccountAccess;

/// <summary>Faux si le compte n'existe plus ou si sa suppression est demandée.</summary>
public sealed record AccountAccessReadModel(bool IsOpen);