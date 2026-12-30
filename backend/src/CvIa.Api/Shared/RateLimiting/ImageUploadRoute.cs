namespace CvIa.Api.Shared.RateLimiting;

/// <summary>
/// Marque l'envoi d'une image que le serveur refait. En plus de sa limite par heure, un compte n'en envoie que quelques-unes à la fois :
/// le calcul est partagé par tout le serveur. Une route n'a qu'une politique, la seconde limite est donc dans le limiteur global.
/// </summary>
internal sealed class ImageUploadRoute;