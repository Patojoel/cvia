using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobApplications.Errors;

/// <summary>UC-090 R8 : le serveur d'envoi n'a pas confirmé. L'e-mail est peut-être parti : il compte dans la limite du jour (R7).</summary>
public sealed class ApplicationSendUncertain() : ServiceUnavailableError(
    "APPLICATION_SEND_UNCERTAIN", "Nous ne savons pas si l'e-mail est parti. Attendez quelques minutes avant de réessayer.");