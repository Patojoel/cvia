using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Le compte a déjà un numéro (UC-012 R1) : changer de numéro est un autre cas d'usage.</summary>
public sealed class PhoneNumberAlreadySet() : BusinessRuleViolation("PHONE_NUMBER_ALREADY_SET", "Ce compte a déjà un numéro de téléphone.");