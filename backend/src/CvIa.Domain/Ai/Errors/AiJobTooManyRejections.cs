using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Ai.Errors;

/// <summary>Trop de tâches payantes sans résultat en 24 h : chacune a été remboursée, mais a coûté des appels au fournisseur d'IA.</summary>
public sealed class AiJobTooManyRejections()
    : BusinessRuleViolation("AI_TOO_MANY_REJECTIONS", "L'assistant n'arrive pas à traiter ces demandes. Vos crédits vous ont été rendus ; réessayez demain.");