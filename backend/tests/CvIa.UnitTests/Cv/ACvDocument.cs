using CvIa.Domain.Cv;

namespace CvIa.UnitTests.Cv;

/// <summary>Un CV complet qui obtient 100 ; chaque test retire ce qu'il veut voir manquer.</summary>
internal static class ACvDocument
{
    public static CvDocument Complete() => new(
        new CvIdentity("Awa Ngono", "Assistante comptable", "Douala", "+237699887766", ""),
        "Assistante comptable avec trois ans d'expérience en cabinet et en entreprise. Saisie, rapprochements bancaires, déclarations fiscales et clôtures mensuelles.",
        [new CvExperience("Aide-comptable", "Sotraco", "Douala", "2022-01", "", ["Saisie de 300 factures par mois.", "Préparation des déclarations de TVA."])],
        [new CvEducation("Licence en comptabilité", "Université de Douala", "Douala", "2021")],
        ["Sage", "Excel", "TVA", "Rapprochement bancaire", "Paie"],
        [new CvLanguage("Français", "Courant"), new CvLanguage("Anglais", "Intermédiaire")],
        [new CvProject("Tableau de trésorerie", "Suivi hebdomadaire sous Excel.")],
        [],
        ["Lecture"]);
}