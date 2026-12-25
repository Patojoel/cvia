using System.Text.RegularExpressions;

namespace CvIa.Domain.Cv;

/// <summary>
/// UC-093 : une ligne abîmée par le modèle (« Gerer les stocks », « Genie d entreprise », un caractère chinois au milieu). Sans source à
/// comparer (voir <see cref="LostCharacters"/>), elle se reconnaît à des mots français courants écrits sans leur accent.
/// </summary>
public static partial class DamagedText
{
    /// <summary>La dernière lettre latine admise : les langues du pays en utilisent (« ŋ », « ɛ »).</summary>
    private const char LastLatin = '\u02AF';

    // Seulement des formes qui ne sont un mot ni en français ni en anglais.
    private static readonly HashSet<string> Flattened =
    [
        "accelerer", "activite", "activites", "ameliorer", "batiment", "batiments", "comptabilite", "controler", "creativite", "creer", "deblayer",
        "deleguer", "demarcher", "depanner", "developper", "developpement", "developpeur", "diplome", "diplomes", "donnees", "echafaudage",
        "economie", "ecouter", "ecrire", "ecriture", "editer", "elaborer", "electricite", "electricien", "electrique", "electronique", "eleves", "enqueter",
        "entrepots", "entrepot", "equipe", "equipes", "equipement", "equipements", "etablir", "etat", "etats", "etude", "etudes", "evaluer", "evenement", "evenements", "fiscalite",
        "geographie", "gerer", "genie", "ingenieur", "ingenierie", "interet", "materiaux", "materiel", "materiels", "mecanicien", "mecanique", "medicaux", "medicale", "metier",
        "metiers", "modele", "modeles", "negociation", "negociations", "negocier", "numerique", "numeriques", "preparer", "proprete",
        "qualite", "reactivite", "realiser", "receptionner", "rediger", "redaction", "reglementation", "reparation", "reparations", "reparer", "reseau", "reseaux", "resoudre", "reunion", "reunions",
        "sante", "securite", "specialise", "specialite", "strategie", "superieur", "superieure", "surete", "systeme", "systemes", "technicite", "telephonique", "telephoniques", "tresorerie", "vehicule",
        "vehicules", "verifier", "veterinaire",
    ];

    public static bool In(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return line.Any(c => char.IsLetter(c) && c > LastLatin)
            || LostApostrophe().IsMatch(line)
            || Word().Matches(line).Any(match => Flattened.Contains(match.Value.ToLowerInvariant()));
    }

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();

    // « conduite d engins », « l entreprise ».
    [GeneratedRegex(@"(?<![\p{L}'’])[dln] \p{L}")]
    private static partial Regex LostApostrophe();
}