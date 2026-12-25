namespace CvIa.Domain.Billing;

/// <summary>
/// UC-073 R3 : le commentaire d'une correction part au journal, qui ne s'efface pas. Une adresse, ou huit chiffres ou plus à la suite, même
/// séparés par des espaces ou de la ponctuation, ressemblent à une personne. Un nom ne se détecte pas : l'aide de l'écran le rappelle.
/// </summary>
public static class CreditAdjustmentComment
{
    private const int DigitsOfANumber = 8;

    public static bool LooksPersonal(string comment)
    {
        ArgumentNullException.ThrowIfNull(comment);
        var digits = 0;
        foreach (var c in comment)
        {
            if (c is '@' or '\uFF20')
            {
                return true;
            }

            // Une lettre coupe le numéro ; un espace, une barre ou un tiret, non.
            digits = char.IsDigit(c) ? digits + 1 : char.IsLetter(c) ? 0 : digits;
            if (digits == DigitsOfANumber)
            {
                return true;
            }
        }

        return false;
    }
}