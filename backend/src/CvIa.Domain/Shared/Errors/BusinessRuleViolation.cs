namespace CvIa.Domain.Shared.Errors;

public abstract class BusinessRuleViolation(string code, string message) : DomainError(code, message);