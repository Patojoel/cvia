using System.Globalization;
using System.Resources;

namespace CvIa.Infrastructure.Documents.Rendering;

/// <summary>UC-042 R6 : les titres des sections, en français ou en anglais (<c>Resources/CvTitles*.resx</c>).</summary>
internal sealed class CvTitles(string language)
{
    private static readonly ResourceManager Texts = new("CvIa.Infrastructure.Documents.Rendering.Resources.CvTitles", typeof(CvTitles).Assembly);

    public CultureInfo Culture { get; } = CultureInfo.GetCultureInfo(language == "en" ? "en" : "fr");

    public string this[string key] => Texts.GetString(key, Culture) ?? key;
}