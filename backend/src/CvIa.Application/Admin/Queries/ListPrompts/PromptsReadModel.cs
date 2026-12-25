namespace CvIa.Application.Admin.Queries.ListPrompts;

/// <summary>Les familles de consignes, par nom. Aucun texte de consigne ne sort.</summary>
public sealed record PromptsReadModel(IReadOnlyList<PromptRow> Prompts);

/// <summary>Une famille de consignes.</summary>
/// <param name="Prompt">cv-assistant, job-offer-reader ou photo-retouch.</param>
/// <param name="ActiveVersion">La version utilisée.</param>
/// <param name="Version">À renvoyer pour changer de version.</param>
/// <param name="Versions">Les versions livrées, de la plus ancienne à la plus récente.</param>
public sealed record PromptRow(string Prompt, string ActiveVersion, int Version, IReadOnlyList<PromptVersionRow> Versions);

/// <summary>Une version livrée et ses appels des 30 derniers jours.</summary>
/// <param name="Name">Ex. <c>cv-assistant/v8</c>.</param>
/// <param name="Calls">Appels au modèle.</param>
/// <param name="Actions">Actions distinctes.</param>
/// <param name="ActionsWithKnownCost">Le diviseur du coût moyen.</param>
/// <param name="KnownCostUsdMicros">Somme des coûts connus, en micro-dollars.</param>
/// <param name="FailedCalls">Appels qui n'ont pas réussi.</param>
public sealed record PromptVersionRow(
    string Name, int Calls, int Actions, int ActionsWithKnownCost, long KnownCostUsdMicros, int FailedCalls);