namespace CvIa.Application.Documents.Queries.GetMyCvDocument;

/// <summary>Un fichier à renvoyer tel quel.</summary>
public sealed record CvFileReadModel(byte[] Content, string ContentType, string FileName);