namespace CvIa.Domain.Shared.Errors;

public abstract class ConflictError(string code, string message) : DomainError(code, message);