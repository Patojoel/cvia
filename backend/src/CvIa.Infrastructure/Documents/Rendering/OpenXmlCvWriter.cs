using System.Globalization;

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace CvIa.Infrastructure.Documents.Rendering;

/// <summary>
/// UC-043 : un Word simple et modifiable, une seule mise en page, sans photo. UC-048 R4 : il garde les couleurs et la police choisies
/// (la police s'affiche si elle est installée sur l'appareil qui ouvre le fichier).
/// </summary>
internal static class OpenXmlCvWriter
{
    public static byte[] Write(CvContent content, CvTheme theme, string font)
    {
        var accent = theme.Accent[1..];
        var muted = theme.Muted[1..];
        var text = theme.Text[1..];
        Paragraph Paragraph(
            string value, int size = 21, bool bold = false, bool italic = false, string? color = null, int spaceBefore = 0, int indent = 0) =>
            Line(value, font, size, bold, italic, color ?? text, spaceBefore, indent);

        using var stream = new MemoryStream();
        using (var word = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var main = word.AddMainDocumentPart();
            var body = new Body();
            body.Append(Paragraph(content.FullName, size: 32, bold: true, color: accent));
            if (content.Headline.Length > 0)
            {
                body.Append(Paragraph(content.Headline, size: 24, color: muted));
            }

            if (content.Contact.Count > 0)
            {
                body.Append(Paragraph(string.Join("  |  ", content.Contact), color: muted));
            }

            if (content.Links.Count > 0)
            {
                body.Append(LinksLine(main, content.Links, font, muted));
            }

            foreach (var section in content.Sections)
            {
                body.Append(Paragraph(section.Title.ToUpperInvariant(), size: 24, bold: true, color: accent, spaceBefore: 240));
                foreach (var entry in section.Entries)
                {
                    var heading = string.Join("   ", new[] { entry.Heading, entry.Period }.Where(t => t.Length > 0));
                    if (heading.Length > 0)
                    {
                        body.Append(Paragraph(heading, bold: true, spaceBefore: 120));
                    }

                    if (entry.Detail.Length > 0)
                    {
                        body.Append(Paragraph(entry.Detail, italic: true, color: muted));
                    }

                    if (entry.Text.Length > 0)
                    {
                        body.Append(Paragraph(entry.Text));
                    }

                    foreach (var bullet in entry.Bullets)
                    {
                        body.Append(Paragraph($"•  {bullet}", indent: 284));
                    }
                }

                foreach (var item in section.Items)
                {
                    body.Append(Paragraph(item));
                }
            }

            body.Append(new SectionProperties(
                new PageSize { Width = 11906U, Height = 16838U },
                new PageMargin { Top = 1134, Bottom = 1134, Left = 1134U, Right = 1134U }));
            main.Document = new Document(body);
            if (theme.Background != "#FFFFFF")
            {
                // Le fond de page ne s'affiche dans Word qu'avec le réglage « displayBackgroundShape ».
                main.Document.PrependChild(new DocumentBackground { Color = theme.Background[1..] });
                main.AddNewPart<DocumentSettingsPart>().Settings = new Settings(new DisplayBackgroundShape());
            }

            main.Document.Save();
        }

        return stream.ToArray();
    }

    /// <summary>UC-108 R7 : les liens sur une ligne, chacun cliquable.</summary>
    private static Paragraph LinksLine(MainDocumentPart main, IReadOnlyList<CvContentLink> links, string font, string color)
    {
        var line = Line("", font, 21, bold: false, italic: false, color, spaceBefore: 0, indent: 0);
        var style = line.GetFirstChild<Run>()!.RunProperties!;
        line.RemoveAllChildren<Run>();
        Run Written(string text) => new((RunProperties)style.CloneNode(true), new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        for (var i = 0; i < links.Count; i++)
        {
            if (i > 0)
            {
                line.Append(Written("  |  "));
            }

            var target = main.AddHyperlinkRelationship(new Uri(links[i].Url), isExternal: true);
            line.Append(new Hyperlink(Written(links[i].Label)) { Id = target.Id });
        }

        return line;
    }

    internal static Paragraph Line(string text, string font, int size, bool bold, bool italic, string color, int spaceBefore, int indent)
    {
        // L'ordre des propriétés suit le schéma OOXML (polices, gras, italique, couleur, taille), sinon Word signale un fichier abîmé.
        var runProperties = new RunProperties(new RunFonts { Ascii = font, HighAnsi = font });
        if (bold)
        {
            runProperties.Append(new Bold());
        }

        if (italic)
        {
            runProperties.Append(new Italic());
        }

        runProperties.Append(new Color { Val = color });

        runProperties.Append(new FontSize { Val = size.ToString(CultureInfo.InvariantCulture) });

        var paragraphProperties = new ParagraphProperties(new SpacingBetweenLines
        {
            Before = spaceBefore.ToString(CultureInfo.InvariantCulture),
            After = "40",
        });
        if (indent > 0)
        {
            paragraphProperties.Append(new Indentation { Left = indent.ToString(CultureInfo.InvariantCulture) });
        }

        return new Paragraph(paragraphProperties, new Run(runProperties, new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
    }
}