namespace CvIa.Domain.Shared.Errors;

public abstract class PayloadTooLargeError(string code, string message) : DomainError(code, message);