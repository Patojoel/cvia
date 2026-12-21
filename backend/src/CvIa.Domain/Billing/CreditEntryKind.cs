namespace CvIa.Domain.Billing;

/// <summary>La nature d'un mouvement de crédits. Chaque cas d'usage de <c>Billing</c> ajoute la sienne.</summary>
public enum CreditEntryKind
{
    WelcomeBonus,
    Purchase,
}