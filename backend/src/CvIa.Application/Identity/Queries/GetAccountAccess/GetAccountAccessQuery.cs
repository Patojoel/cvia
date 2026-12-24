using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Queries.GetAccountAccess;

/// <summary>UC-010 R4, UC-072 RC2 : le compte du jeton peut-il encore servir, et est-il admin ? Lue à chaque requête authentifiée.</summary>
public sealed record GetAccountAccessQuery(Guid UserId) : IQuery<AccountAccessReadModel>;