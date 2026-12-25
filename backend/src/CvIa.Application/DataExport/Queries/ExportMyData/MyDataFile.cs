namespace CvIa.Application.DataExport.Queries.ExportMyData;

/// <summary>Une archive ZIP : un fichier JSON, les images du compte et une notice.</summary>
/// <param name="Content">À fermer après l'envoi : le fichier temporaire s'efface alors.</param>
/// <param name="FileName">Dans la langue du compte.</param>
public sealed record MyDataFile(Stream Content, string FileName);