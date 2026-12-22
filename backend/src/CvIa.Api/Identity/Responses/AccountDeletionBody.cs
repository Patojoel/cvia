namespace CvIa.Api.Identity.Responses;

/// <summary>La suppression est enregistrée ; le compte est bloqué et sera effacé à <paramref name="PurgeAfter"/>.</summary>
/// <param name="PurgeAfter">Date à laquelle toutes les données du compte seront effacées.</param>
public sealed record AccountDeletionBody(DateTimeOffset PurgeAfter);