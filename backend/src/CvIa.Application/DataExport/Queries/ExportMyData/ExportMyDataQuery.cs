using CvIa.Application.Shared;

namespace CvIa.Application.DataExport.Queries.ExportMyData;

/// <summary>UC-107 : tout ce que le service garde sur ce compte, dans un fichier à garder.</summary>
/// <param name="UserId">Vient d'<c>ICurrentUser</c>, jamais de la requête.</param>
public sealed record ExportMyDataQuery(Guid UserId) : IQuery<MyDataFile>;