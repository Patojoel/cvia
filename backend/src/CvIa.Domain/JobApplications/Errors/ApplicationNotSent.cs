using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-090 R8 : le serveur d'envoi n'a pas pris le message ; rien n'est gardé comme envoyé.</summary>
public sealed class ApplicationNotSent() : ServiceUnavailableError("APPLICATION_NOT_SENT", "L'e-mail n'a pas pu partir. Réessayez dans un instant.");