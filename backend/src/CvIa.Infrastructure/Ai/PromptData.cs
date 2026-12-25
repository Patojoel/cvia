using Microsoft.Extensions.AI;

namespace CvIa.Infrastructure.Ai;

/// <summary>Un texte non fiable (CV, offre, page) envoyé à un modèle : entre balises, comme une donnée, sans pouvoir les fermer.</summary>
internal static class PromptData
{
    public static TextContent Tagged(string tag, string text)
    {
        // Une seule passe laisserait « </don</donnees>nees> » reformer la balise.
        var end = $"</{tag}>";
        while (text.Contains(end, StringComparison.OrdinalIgnoreCase))
        {
            text = text.Replace(end, "", StringComparison.OrdinalIgnoreCase);
        }

        return new TextContent($"<{tag}>\n{text}\n{end}");
    }
}