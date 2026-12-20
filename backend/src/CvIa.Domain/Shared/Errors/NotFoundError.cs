namespace CvIa.Domain.Shared.Errors;

public abstract class NotFoundError(string code, string message) : DomainError(code, message);