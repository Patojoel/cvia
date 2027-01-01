using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobCatalog.Errors;

public sealed class JobSourceListTooLarge() : PayloadTooLargeError("JOB_SOURCE_LIST_TOO_LARGE", "Le fichier dépasse 5 Mo.");