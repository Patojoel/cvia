using CvIa.Application.Documents.Ports;
using CvIa.Domain.Documents;
using CvIa.Infrastructure.Shared.Images;

using QuestPDF.Drawing;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CvIa.Infrastructure.Documents.Rendering;

/// <summary>
/// UC-041 à UC-043 : PDF et aperçu par QuestPDF (licence Community, à revoir avant la production), Word par <see cref="OpenXmlCvWriter"/>.
/// Le texte du candidat est posé tel quel : QuestPDF ne l'interprète jamais (ni balise, ni script).
/// </summary>
internal sealed class QuestPdfCvRenderer(RenderingLimit limit) : ICvRenderer
{
    private const float SidebarWidth = 180;

    /// <summary>
    /// UC-048 : le nom de famille inscrit dans chaque fichier de police (les fichiers statiques de Merriweather et Source Sans 3
    /// gardent le nom de l'instance d'origine) ; Lato est fournie par QuestPDF.
    /// </summary>
    private static readonly Dictionary<string, string> FontFamilies = new()
    {
        [CvFonts.Lato] = "Lato",
        [CvFonts.Inter] = "Inter",
        [CvFonts.Merriweather] = "Merriweather Light 18pt",
        [CvFonts.SourceSans] = "Source Sans 3 ExtraLight",
    };

    /// <summary>Le nom à demander à Word, qui cherche la police installée sur l'appareil.</summary>
    private static readonly Dictionary<string, string> WordFonts = new()
    {
        [CvFonts.Lato] = "Lato",
        [CvFonts.Inter] = "Inter",
        [CvFonts.Merriweather] = "Merriweather",
        [CvFonts.SourceSans] = "Source Sans 3",
    };

    static QuestPdfCvRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var assembly = typeof(QuestPdfCvRenderer).Assembly;
        foreach (var resource in assembly.GetManifestResourceNames().Where(n => n.EndsWith(".ttf", StringComparison.Ordinal)))
        {
            FontManager.RegisterFontFromEmbeddedResource(assembly, resource);
        }
    }

    public Task<byte[]> Pdf(CvRendering rendering, CancellationToken cancellationToken) =>
        limit.Run(() => Compose(rendering).GeneratePdf(), cancellationToken);

    public Task<byte[]> Preview(CvRendering rendering, CancellationToken cancellationToken) =>
        limit.Run(
            () => Compose(rendering).GenerateImages(new ImageGenerationSettings { ImageFormat = ImageFormat.Png, RasterDpi = 96 }).First(),
            cancellationToken);

    public Task<byte[]> Word(CvRendering rendering, CancellationToken cancellationToken) =>
        limit.Run(
            () => OpenXmlCvWriter.Write(
                CvContent.From(rendering.Printable, new CvTitles(rendering.Language)),
                CvTheme.Of(rendering.Template, rendering.Style),
                WordFonts[rendering.Style.Font]),
            cancellationToken);

    private static Document Compose(CvRendering rendering)
    {
        var content = CvContent.From(rendering.Printable, new CvTitles(rendering.Language));
        var theme = CvTheme.Of(rendering.Template, rendering.Style);
        var photo = rendering.Photo?.Content;

        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.DefaultTextStyle(style =>
                style.FontFamily(FontFamilies[theme.Font]).FontSize(theme.BodySize).FontColor(Color.FromHex(theme.Text)).LineHeight(1.25f));
            page.PageColor(Color.FromHex(theme.Background));
            if (theme.Sidebar)
            {
                page.Margin(0);
                page.Background().Row(row => row.ConstantItem(SidebarWidth).Background(Color.FromHex(theme.Accent)));
                page.Content().Row(row =>
                {
                    row.ConstantItem(SidebarWidth).Padding(22).Element(side => Sidebar(side, content, theme, photo));
                    row.RelativeItem().PaddingVertical(32).PaddingHorizontal(28).Element(main => Main(main, content, theme, side: false));
                });
            }
            else
            {
                page.Margin(theme.BodySize < 10 ? 28 : 40);
                page.Content().Column(column =>
                {
                    column.Spacing(theme.Spacing);
                    column.Item().Element(header => Header(header, content, theme, photo));
                    column.Item().Element(main => Sections(main, content.Sections, theme, onAccent: false));
                });
            }
        }));
    }

    private static void Header(IContainer container, CvContent content, CvTheme theme, byte[]? photo)
    {
        container.PaddingBottom(theme.Spacing).BorderBottom(1).BorderColor(Color.FromHex(theme.Accent)).PaddingBottom(theme.Spacing).Row(row =>
        {
            if (photo is not null && theme.Centered)
            {
                Photo(row.ConstantItem(84).Height(84), photo, theme, 84);
                row.ConstantItem(16);
            }

            row.RelativeItem().Column(column =>
            {
                column.Spacing(3);
                Aligned(column.Item(), theme).Text(content.FullName).FontSize(theme.BodySize + 12).Bold().FontColor(Color.FromHex(theme.Accent));
                if (content.Headline.Length > 0)
                {
                    Aligned(column.Item(), theme).Text(content.Headline).FontSize(theme.BodySize + 2).FontColor(Color.FromHex(theme.Muted));
                }

                if (content.Contact.Count > 0)
                {
                    Aligned(column.Item(), theme).Text(string.Join("  |  ", content.Contact)).FontColor(Color.FromHex(theme.Muted));
                }

                if (content.Links.Count > 0)
                {
                    Aligned(column.Item(), theme).Text(text =>
                    {
                        for (var i = 0; i < content.Links.Count; i++)
                        {
                            if (i > 0)
                            {
                                text.Span("  |  ").FontColor(Color.FromHex(theme.Muted));
                            }

                            text.Hyperlink(content.Links[i].Label, content.Links[i].Url).FontColor(Color.FromHex(theme.Muted));
                        }
                    });
                }
            });

            if (photo is not null && !theme.Centered)
            {
                row.ConstantItem(16);
                Photo(row.ConstantItem(84).Height(84), photo, theme, 84);
            }
        });
    }

    /// <summary>UC-048 : la photo carrée, ou ronde.</summary>
    private static void Photo(IContainer container, byte[] photo, CvTheme theme, float size) =>
        (theme.RoundPhoto ? container.CornerRadius(size / 2) : container).Image(photo).FitArea();

    private static IContainer Aligned(IContainer container, CvTheme theme) => theme.Centered ? container.AlignCenter() : container;

    private static void Sidebar(IContainer container, CvContent content, CvTheme theme, byte[]? photo) =>
        container.Column(column =>
        {
            column.Spacing(theme.Spacing + 4);
            if (photo is not null)
            {
                Photo(column.Item().Width(SidebarWidth - 44).Height(SidebarWidth - 44), photo, theme, SidebarWidth - 44);
            }

            if (content.Contact.Count > 0 || content.Links.Count > 0)
            {
                column.Item().Column(contact =>
                {
                    contact.Spacing(3);
                    foreach (var line in content.Contact)
                    {
                        contact.Item().Text(line).FontColor(Color.FromHex(theme.OnAccent));
                    }

                    foreach (var link in content.Links)
                    {
                        contact.Item().Hyperlink(link.Url).Text(link.Label).FontColor(Color.FromHex(theme.OnAccent));
                    }
                });
            }

            column.Item().Element(side => Sections(side, [.. content.Sections.Where(s => s.Side)], theme, onAccent: true));
        });

    private static void Main(IContainer container, CvContent content, CvTheme theme, bool side) =>
        container.Column(column =>
        {
            column.Spacing(theme.Spacing);
            column.Item().Text(content.FullName).FontSize(theme.BodySize + 12).Bold().FontColor(Color.FromHex(theme.Accent));
            if (content.Headline.Length > 0)
            {
                column.Item().Text(content.Headline).FontSize(theme.BodySize + 2).FontColor(Color.FromHex(theme.Muted));
            }

            column.Item().Element(main => Sections(main, [.. content.Sections.Where(s => s.Side == side)], theme, onAccent: false));
        });

    private static void Sections(IContainer container, IReadOnlyList<CvSection> sections, CvTheme theme, bool onAccent) =>
        container.Column(column =>
        {
            column.Spacing(theme.Spacing + 2);
            foreach (var section in sections)
            {
                column.Item().Column(block =>
                {
                    block.Spacing(theme.Spacing / 2);
                    Title(block.Item(), section.Title, theme, onAccent);
                    foreach (var entry in section.Entries)
                    {
                        block.Item().Element(item => Entry(item, entry, theme));
                    }

                    if (section.Items.Count > 0)
                    {
                        Items(block.Item(), section.Items, theme, onAccent);
                    }
                });
            }
        });

    private static void Title(IContainer container, string title, CvTheme theme, bool onAccent)
    {
        var color = Color.FromHex(onAccent ? theme.OnAccent : theme.Accent);
        var titled = theme.Centered ? container.AlignCenter() : container.BorderBottom(0.5f).BorderColor(color).PaddingBottom(2);
        titled.Text(title.ToUpper(System.Globalization.CultureInfo.InvariantCulture)).FontSize(theme.BodySize + 1).Bold().LetterSpacing(0.04f).FontColor(color);
    }

    private static void Items(IContainer container, IReadOnlyList<string> items, CvTheme theme, bool onAccent)
    {
        if (theme.BodySize < 10 || theme.Centered)
        {
            Aligned(container, theme).Text(string.Join("  ·  ", items)).FontColor(Color.FromHex(onAccent ? theme.OnAccent : theme.Text));
            return;
        }

        container.Column(column =>
        {
            column.Spacing(2);
            foreach (var item in items)
            {
                column.Item().Text(item).FontColor(Color.FromHex(onAccent ? theme.OnAccent : theme.Text));
            }
        });
    }

    private static void Entry(IContainer container, CvEntry entry, CvTheme theme) =>
        container.Column(column =>
        {
            column.Spacing(2);
            if (entry.Heading.Length > 0 || entry.Period.Length > 0)
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text(entry.Heading).Bold();
                    if (entry.Period.Length > 0)
                    {
                        row.AutoItem().PaddingLeft(8).Text(entry.Period).FontColor(Color.FromHex(theme.Muted));
                    }
                });
            }

            if (entry.Detail.Length > 0)
            {
                column.Item().Text(entry.Detail).Italic().FontColor(Color.FromHex(theme.Muted));
            }

            if (entry.Text.Length > 0)
            {
                column.Item().Text(entry.Text);
            }

            foreach (var bullet in entry.Bullets)
            {
                column.Item().PaddingLeft(theme.Spacing).Row(row =>
                {
                    row.ConstantItem(10).Text("•");
                    row.RelativeItem().Text(bullet);
                });
            }
        });
}