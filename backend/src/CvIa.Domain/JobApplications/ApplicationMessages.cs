using System.Globalization;

using CvIa.Domain.Cv;

namespace CvIa.Domain.JobApplications;

/// <summary>
/// UC-090 R4 : le message proposé, composé des faits du CV et de l'offre, dans la langue de l'offre. Il s'adresse à l'employeur : sa langue
/// n'est pas celle de l'interface. Un fait absent fait disparaître sa phrase, rien n'est inventé.
/// </summary>
public static class ApplicationMessages
{
    private const int NamedSkills = 3;

    public static string Subject(ApplicationFacts facts)
    {
        var what = string.Join(", ", new[] { facts.OfferTitle, facts.FullName }.Where(part => part.Length > 0));
        return Clip((facts.IsEnglish, what.Length > 0) switch
        {
            (true, true) => $"Application: {what}",
            (true, false) => "Job application",
            (false, true) => $"Candidature : {what}",
            (false, false) => "Candidature",
        });
    }

    public static string FollowUpSubject(ApplicationFacts facts) =>
        Clip(facts.IsEnglish ? $"Follow-up, {Subject(facts)}" : $"Relance, {Subject(facts)}");

    public static string Email(ApplicationFacts facts)
    {
        var english = facts.IsEnglish;
        var experience = Experience(facts);
        var skills = facts.MatchedSkills.Count == 0
            ? ""
            : english ? $"I work with {Join(facts.MatchedSkills, "and")}." : $"Je maîtrise {Join(facts.MatchedSkills, "et")}.";
        return Paragraphs(
            english ? "Dear Sir or Madam," : "Madame, Monsieur,",
            Sentences(Interest(facts, english ? "I am applying for" : "Je vous présente ma candidature"), experience, skills),
            english
                ? $"My CV is attached. I am available for an interview{In(facts.City, "in")}."
                : $"Mon CV est joint à ce message. Je suis disponible pour un entretien{In(facts.City, "à")}.",
            Signature(facts));
    }

    public static string WhatsApp(ApplicationFacts facts)
    {
        var english = facts.IsEnglish;
        var who = string.Join(", ", new[] { facts.FullName, facts.Headline }.Where(part => part.Length > 0));
        return Sentences(
            who.Length == 0 ? (english ? "Hello." : "Bonjour.") : english ? $"Hello, I am {who}." : $"Bonjour, je suis {who}.",
            Interest(facts, ""),
            english ? "Here is my CV. When could we meet?" : "Voici mon CV. Quand pouvons-nous nous rencontrer\u00a0?");
    }

    /// <summary>UC-092 R2.</summary>
    public static string FollowUp(ApplicationFacts facts, DateTimeOffset firstSentAt)
    {
        var english = facts.IsEnglish;
        var date = firstSentAt.ToString("d MMMM", CultureInfo.GetCultureInfo(english ? "en-GB" : "fr-FR"));
        var offer = Quoted(facts);
        var body = english
            ? $"I sent you my application{(offer.Length > 0 ? $" for {offer}" : "")} on {date}. Have you had a chance to read it?"
            : $"Je vous ai envoyé ma candidature{(offer.Length > 0 ? $" pour l'annonce {offer}" : "")} le {date}. Avez-vous pu la lire\u00a0?";
        return Paragraphs(
            english ? "Hello," : "Bonjour,",
            body,
            english ? "I am still very interested and available for an interview." : "Ce poste m'intéresse toujours et je reste disponible pour un entretien.",
            Signature(facts));
    }

    private static string Interest(ApplicationFacts facts, string opening)
    {
        var offer = Quoted(facts);
        if (opening.Length == 0)
        {
            return facts.IsEnglish
                ? offer.Length > 0 ? $"I am interested in your {offer} position." : "I am interested in your job offer."
                : offer.Length > 0 ? $"Votre annonce {offer} m'intéresse." : "Votre annonce m'intéresse.";
        }

        return facts.IsEnglish
            ? $"{opening} {(offer.Length > 0 ? $"your {offer} position" : "your job offer")}."
            : $"{opening}{(offer.Length > 0 ? $" pour votre annonce {offer}" : "")}.";
    }

    private static string Experience(ApplicationFacts facts)
    {
        if (facts.LastJobTitle.Length == 0 || facts.LastJobCompany.Length == 0)
        {
            return "";
        }

        return (facts.IsEnglish, facts.IsCurrentJob) switch
        {
            (true, true) => $"My current position: {facts.LastJobTitle}, {facts.LastJobCompany}.",
            (true, false) => $"My last position: {facts.LastJobTitle}, {facts.LastJobCompany}.",
            (false, true) => $"Mon poste actuel\u00a0: {facts.LastJobTitle}, {facts.LastJobCompany}.",
            (false, false) => $"Mon dernier poste\u00a0: {facts.LastJobTitle}, {facts.LastJobCompany}.",
        };
    }

    private static string Quoted(ApplicationFacts facts) =>
        facts.OfferTitle.Length == 0 ? "" : facts.IsEnglish ? $"\"{facts.OfferTitle}\"" : $"«\u00a0{facts.OfferTitle}\u00a0»";

    private static string In(string city, string word) => city.Length == 0 ? "" : $" {word} {city}";

    /// <summary>UC-098 : un corps d'e-mail suivi de la formule et des coordonnées du candidat.</summary>
    public static string WithSignature(string body, ApplicationFacts facts) => Paragraphs(body, Signature(facts));

    private static string Signature(ApplicationFacts facts) =>
        string.Join('\n', new[] { facts.IsEnglish ? "Kind regards," : "Cordialement,", facts.FullName, facts.Phone }.Where(line => line.Length > 0));

    private static string Join(IReadOnlyList<string> values, string and)
    {
        var named = values.Take(NamedSkills).ToList();
        return named.Count == 1 ? named[0] : $"{string.Join(", ", named.SkipLast(1))} {and} {named[^1]}";
    }

    private static string Sentences(params string[] sentences) => string.Join(' ', sentences.Where(sentence => sentence.Length > 0));

    private static string Paragraphs(params string[] paragraphs) => string.Join("\n\n", paragraphs.Where(paragraph => paragraph.Length > 0));

    private static string Clip(string text) => text.Length <= ApplicationRules.MaxSubject ? text : text[..ApplicationRules.MaxSubject].TrimEnd();
}

/// <summary>Les faits qui composent le message. Un texte vide = fait absent.</summary>
public sealed record ApplicationFacts(
    bool IsEnglish,
    string OfferTitle,
    string FullName,
    string Headline,
    string City,
    string Phone,
    string LastJobTitle,
    string LastJobCompany,
    bool IsCurrentJob,
    IReadOnlyList<string> MatchedSkills)
{
    /// <summary>Chaque fait sur une ligne, sans caractère invisible, le titre sans lien ni numéro : l'annonce est un texte non fiable, et le message part tel quel (UC-090 R3).</summary>
    public ApplicationFacts Clean() => this with
    {
        OfferTitle = EmployerTexts.Title(ApplicationRules.OneLine(OfferTitle)),
        FullName = ApplicationRules.OneLine(FullName),
        Headline = ApplicationRules.OneLine(Headline),
        City = ApplicationRules.OneLine(City),
        Phone = ApplicationRules.OneLine(Phone),
        LastJobTitle = ApplicationRules.OneLine(LastJobTitle),
        LastJobCompany = ApplicationRules.OneLine(LastJobCompany),
        MatchedSkills = [.. MatchedSkills.Select(skill => EmployerTexts.Title(ApplicationRules.OneLine(skill))).Where(skill => skill.Length > 0)],
    };
}