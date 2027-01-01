using System.Text.RegularExpressions;

namespace CvIa.Domain.JobCatalog;

/// <summary>
/// UC-120 R8 : l'annonce demande-t-elle de l'argent au candidat ? Phrase par phrase ; en cas de doute, oui. Une phrase qui dit qu'on ne
/// demande rien ne compte pas.
/// </summary>
public static partial class MoneyRequests
{
    public static bool Asks(string text) => Split(text).Any(IsAsking);

    /// <summary>
    /// Un mot ou un montant d'argent hors du salaire : les règles n'y voient pas de demande, mais une page lue sans IA prend alors l'avis de
    /// l'assistant. Le montant du salaire, écrit une fois à sa place, ne compte pas ; « payer » ou « frais », si.
    /// </summary>
    public static bool Mentions(string text, string? salary)
    {
        // Sans chiffre, ce « salaire » venu de la page pourrait effacer les mots que l'on cherche.
        var said = PostingText.Plain(salary) is var plain && plain.Any(char.IsAsciiDigit) ? plain : "";
        return Split(text).Any(sentence => IsMentioned(sentence, said));
    }

    /// <summary>Les phrases qui parlent d'argent, bornées : ce que l'assistant doit lire d'une page plus longue que ce qu'il reçoit.</summary>
    public static string Passages(string text, int maxLength)
    {
        var passages = string.Join('\n', Split(text).Where(sentence => IsMentioned(sentence, "")).Select(sentence => sentence.Trim()));
        return passages.Length <= maxLength ? passages : passages[..maxLength];
    }

    private static bool IsMentioned(string sentence, string salary)
    {
        var hasAmount = Amount().IsMatch(sentence);
        var isSending = IsSending(sentence);
        // Une négation (« formation gratuite ») n'efface ni un montant, ni un envoi.
        if (Nothing().IsMatch(sentence) && !hasAmount && !isSending)
        {
            return false;
        }

        return isSending || MoneyWord().IsMatch(sentence) || (hasAmount && Amount().IsMatch(WithoutSalary(sentence, salary)));
    }

    // Une seule fois : « Salaire : 150 000 F, tenue de 20 000 F à votre charge » garde son second montant.
    private static string WithoutSalary(string sentence, string salary)
    {
        var at = salary.Length == 0 ? -1 : sentence.IndexOf(salary, StringComparison.Ordinal);
        if (Salary().IsMatch(sentence))
        {
            return at >= 0 ? sentence.Remove(at, salary.Length) : Amount().Replace(sentence, " ", 1);
        }

        // Seul sur sa ligne, ou avec « par mois » : c'est le salaire. « Prévoir 15 000 F » n'en est pas un.
        return at >= 0 && !Period().Replace(sentence.Remove(at, salary.Length), " ").Any(char.IsLetter) ? "" : sentence;
    }

    // Un nombre sans monnaie (« envoie 5000 au 699123456 »), près d'un verbe d'envoi : ni un numéro, ni une date, ni une année.
    private static bool IsSending(string sentence) =>
        Sending().IsMatch(sentence)
        && Number().Matches(Date().Replace(PostingText.Scrub(sentence), " "))
            .Any(number => number.Value is not (['1', '9', _, _] or ['2', '0', '2' or '3', _]));

    private static string[] Split(string text) => Sentences().Split(PostingText.Plain(text.Replace('\n', '.')));

    private static bool IsPaymentOfAnAmount(string sentence) => Amount().IsMatch(sentence) && Payment().IsMatch(sentence);

    private static bool IsAsking(string sentence)
    {
        // « Formation gratuite, versez 15 000 F » : la négation n'efface pas un montant à payer.
        if (Nothing().IsMatch(sentence) && !IsPaymentOfAnAmount(sentence))
        {
            return false;
        }

        // Des frais qui ne peuvent être que ceux d'un candidat suffisent seuls.
        if (CandidateFee().IsMatch(sentence))
        {
            return true;
        }

        var hasAmount = Amount().IsMatch(sentence);
        var hasPayment = Payment().IsMatch(sentence);
        return (Fee().IsMatch(sentence) && (hasAmount || hasPayment))
            || (hasAmount && (hasPayment || ForTheApplication().IsMatch(sentence)))
            || (MobileMoney().IsMatch(sentence) && (hasAmount || hasPayment));
    }

    // Un point ou une virgule dans « 15.000 » ne coupe pas la phrase.
    [GeneratedRegex(@"(?<!\d)[.;!?]|[.;!?](?!\d)|, (?=mais |but )", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Sentences();

    [GeneratedRegex(
        @"\b(aucuns? (frais|paiement|somme|argent)|sans (aucuns? )?frais|sans paiement|ne (demande|demandons|reclame|reclamons|exige|exigeons) (aucun|pas|jamais)|n'exige|jamais demand|pas de frais|gratuit|no (application |registration |processing )?fees?|without (any )?fees?|free of charge|never (ask|charge|request)|do(es)? not (ask|charge|request|require))",
        RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Nothing();

    [GeneratedRegex(
        @"\b(frais (de |d')(dossier|inscription|candidature|traitement|recrutement|visa|etude)|droits? d'inscription|(application|registration|processing|recruitment) fees?)\b",
        RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex CandidateFee();

    [GeneratedRegex(@"\b(frais|caution|fees?|deposit)\b", RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Fee();

    [GeneratedRegex(@"\b(payer|payez|payable|verser|versez|regler|reglez|deposer|deposez|envoyer|envoyez|pay|send|transfer)\b",
        RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Payment();

    [GeneratedRegex(@"\b(pour (le |la |votre )?(dossier|inscription|candidature))\b",
        RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex ForTheApplication();

    // En chiffres (« 15 000 F », « 15000frs », « $50 ») ou en lettres (« quinze mille francs »).
    [GeneratedRegex(
        @"\d[\d .,]{2,20}\s?(f\s?cfa\b|cfa\b|xaf\b|xof\b|francs\b|frs\b|f\b|cad\b|usd\b|eur\b|dollars?\b|€|\$)|(\$|€)\s?\d|\b(cent|cents|mille|millions?) (de )?(francs?|frs|f ?cfa|cfa|xaf|xof|dollars?|euros?)\b",
        RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Amount();

    [GeneratedRegex(@"\b(mobile money|orange money|momo|western union)\b", RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex MobileMoney();

    [GeneratedRegex(
        @"\b(frais|caution|fees?|deposit|paiement|payment|payer|payez|payable|verser|versez|regler|reglez|argent|somme|virement|pay|mobile money|orange money|om|momo|western union)\b",
        RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex MoneyWord();

    [GeneratedRegex(
        @"\b(envoi|envoie|envoyer|envoyez|verse|verser|versez|paie|paye|payer|payez|remets|remettre|remettez|apporte|apporter|apportez|depose|deposer|deposez|depot|transfere|transferer|transferez|prevoir|prevoyez|venir avec|venez avec|viens avec|cout|coute|send|pay|transfer|bring|come with|deposit|cost|costs)\b",
        RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Sending();

    [GeneratedRegex(@"\b(\d{1,3}([ .,]\d{3})+|\d{4,7}|\d{1,4} ?(k|mille))\b", RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Number();

    [GeneratedRegex(@"\b\d{1,4} ?[/.\-] ?\d{1,2} ?[/.\-] ?\d{1,4}\b", RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Date();

    [GeneratedRegex(@"\b(net|nette|brut|brute|gross|par|per|mois|month|an|year|semaine|week|jour|day|heure|hour)\b",
        RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Period();

    [GeneratedRegex(@"\b(salaire|remuneration|salary|wage)", RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Salary();
}