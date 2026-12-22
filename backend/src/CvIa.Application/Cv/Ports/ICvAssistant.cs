using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Ports;

/// <summary>
/// L'assistant IA du module CV. Le texte du candidat est une donnée, jamais une consigne ; aucune réponse n'ajoute d'information (R5 du PRD).
/// Indisponible : <see cref="Domain.Ai.Errors.AiUnavailable"/>.
/// </summary>
public interface ICvAssistant
{
    /// <summary>UC-032 : propose une version mieux écrite, en lignes (une mission par ligne ; le résumé en une ligne).</summary>
    Task<IReadOnlyList<string>> Rewrite(string text, RewriteKind kind, string language, CancellationToken cancellationToken);

    /// <summary>UC-033 : le texte d'un enregistrement vocal (français ou anglais).</summary>
    Task<string> Transcribe(byte[] audio, string contentType, string language, CancellationToken cancellationToken);

    /// <summary>UC-034 : range le contenu d'un ancien CV (texte extrait, ou image) dans les sections du document.</summary>
    Task<CvDocument> Read(CvSource source, CancellationToken cancellationToken);

    /// <summary>UC-031 : met en forme le CV à partir des réponses du parcours, sans rien ajouter.</summary>
    Task<CvDocument> Compose(CvDocument answers, CancellationToken cancellationToken);

    /// <summary>
    /// UC-047 : propose des versions mieux écrites des sections demandées (deux variantes au plus). Seul le texte de ces sections est
    /// repris ensuite ; le reste de chaque document rendu est ignoré.
    /// </summary>
    Task<IReadOnlyList<CvDocument>> Improve(CvDocument cv, CvImproveRequest request, CancellationToken cancellationToken);
}

/// <summary>Les sections à améliorer, le ton (none, shorter, formal, impactful), la consigne du candidat (une donnée) et la langue du CV.</summary>
public sealed record CvImproveRequest(IReadOnlyList<CvSection> Sections, string Tone, string Instruction, string Language);

public enum RewriteKind
{
    Summary,
    Missions,
}

/// <summary>Ce que l'assistant lit : le texte d'un PDF ou d'un Word, ou une image.</summary>
public sealed record CvSource(string? Text, byte[]? Image, string? ImageContentType);