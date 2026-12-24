using System.Text.Encodings.Web;
using System.Text.Json;

namespace CvIa.Infrastructure.Cv.Assistant;

/// <summary>
/// Les données envoyées au modèle : accents et apostrophes en clair (codés « \\u00e9 », ils reviennent parfois perdus), mais « &lt; » et « &gt; »
/// codés, pour qu'aucun texte ne ferme sa balise.
/// </summary>
internal static class AssistantJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Data<T>(T value) => JsonSerializer.Serialize(value, Options)
        .Replace("<", "\\u003c", StringComparison.Ordinal)
        .Replace(">", "\\u003e", StringComparison.Ordinal);
}