namespace CvIa.Domain.Shared.Errors;

/// <summary>Trop de mises en page ou d'images à refaire en même temps : plutôt attendre que vider la mémoire du serveur.</summary>
public sealed class ServerBusy() : ServiceUnavailableError("SERVER_BUSY", "Beaucoup de demandes en ce moment. Réessayez dans un instant.");