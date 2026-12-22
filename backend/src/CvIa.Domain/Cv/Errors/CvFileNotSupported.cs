using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-034 R8 : ni PDF, ni Word (.docx), ni image JPEG, PNG ou WebP, ou plus de 10 Mo.</summary>
public sealed class CvFileNotSupported() : BusinessRuleViolation("CV_FILE_NOT_SUPPORTED", "Ce fichier n'est pas accepté. Choisissez un PDF, un Word (.docx) ou une photo de 10 Mo au plus.");