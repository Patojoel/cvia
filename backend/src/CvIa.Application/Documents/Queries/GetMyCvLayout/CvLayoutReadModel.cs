namespace CvIa.Application.Documents.Queries.GetMyCvLayout;

/// <summary>UC-041, UC-045 : le choix mémorisé (ou celui proposé d'après le pays), et ce que le pays propose.</summary>
/// <param name="Template">Modèle choisi, ou le premier du pays.</param>
/// <param name="Format">Format choisi, ou celui du pays.</param>
/// <param name="ShowPhoto">Afficher la photo là où le format le permet.</param>
/// <param name="Templates">Modèles proposés dans le pays du compte, dans l'ordre.</param>
/// <param name="Formats">Tous les formats.</param>
/// <param name="SuggestedFormat">Format proposé pour le pays du compte.</param>
/// <param name="IsSaved">Vrai si le candidat a déjà enregistré un choix.</param>
public sealed record CvLayoutReadModel(
    string Template,
    string Format,
    bool ShowPhoto,
    IReadOnlyList<string> Templates,
    IReadOnlyList<string> Formats,
    string SuggestedFormat,
    bool IsSaved);