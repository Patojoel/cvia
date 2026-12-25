using CvIa.Application.Documents.Ports;
using CvIa.Infrastructure.Shared.Images;

using DocumentFormat.OpenXml.Packaging;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

using W = DocumentFormat.OpenXml.Wordprocessing;

namespace CvIa.Infrastructure.Documents.Rendering;

/// <summary>
/// UC-062 R6 : une lettre sobre sur une page A4, PDF par QuestPDF (licence réglée par <see cref="QuestPdfCvRenderer"/>), Word par Open
/// XML. Expéditeur en haut à gauche, destinataire à droite, lieu et date, objet, puis le texte paragraphe par paragraphe.
/// </summary>
internal sealed class CoverLetterRenderer(RenderingLimit limit) : ICoverLetterRenderer
{
    private const string Font = "Lato";
    private const string Ink = "1F2937";
    private const string Muted = "4B5563";

    static CoverLetterRenderer() => QuestPDF.Settings.License = LicenseType.Community;

    public Task<byte[]> Pdf(CoverLetterRendering rendering, CancellationToken cancellationToken) => limit.Run(() => Pdf(rendering), cancellationToken);

    public Task<byte[]> Word(CoverLetterRendering rendering, CancellationToken cancellationToken) => limit.Run(() => Word(rendering), cancellationToken);

    private static byte[] Pdf(CoverLetterRendering rendering) =>
        Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(56);
            page.DefaultTextStyle(style => style.FontFamily(Font).FontSize(11).FontColor(Color.FromHex(Ink)).LineHeight(1.35f));
            page.Content().Column(column =>
            {
                column.Spacing(4);
                column.Item().Text(rendering.FullName).Bold().FontSize(13);
                foreach (var line in rendering.Contact)
                {
                    column.Item().Text(line).FontColor(Color.FromHex(Muted));
                }

                column.Item().PaddingTop(18).AlignRight().Column(recipient =>
                {
                    foreach (var line in rendering.Recipient)
                    {
                        recipient.Item().AlignRight().Text(line);
                    }

                    recipient.Item().PaddingTop(12).AlignRight().Text(rendering.DateLine);
                });
                column.Item().PaddingTop(18).Text(rendering.Subject).Bold();
                foreach (var paragraph in Paragraphs(rendering.Body))
                {
                    column.Item().PaddingTop(8).Text(paragraph);
                }
            });
        })).GeneratePdf();

    private static byte[] Word(CoverLetterRendering rendering)
    {
        using var stream = new MemoryStream();
        using (var word = WordprocessingDocument.Create(stream, DocumentFormat.OpenXml.WordprocessingDocumentType.Document))
        {
            var main = word.AddMainDocumentPart();
            var body = new W.Body();
            body.Append(OpenXmlCvWriter.Line(rendering.FullName, Font, 26, bold: true, italic: false, Ink, spaceBefore: 0, indent: 0));
            foreach (var line in rendering.Contact)
            {
                body.Append(OpenXmlCvWriter.Line(line, Font, 22, bold: false, italic: false, Muted, spaceBefore: 0, indent: 0));
            }

            var first = true;
            foreach (var line in rendering.Recipient)
            {
                body.Append(Right(OpenXmlCvWriter.Line(line, Font, 22, bold: false, italic: false, Ink, first ? 360 : 0, indent: 0)));
                first = false;
            }

            body.Append(Right(OpenXmlCvWriter.Line(rendering.DateLine, Font, 22, bold: false, italic: false, Ink, spaceBefore: 240, indent: 0)));
            body.Append(OpenXmlCvWriter.Line(rendering.Subject, Font, 22, bold: true, italic: false, Ink, spaceBefore: 360, indent: 0));
            foreach (var paragraph in Paragraphs(rendering.Body))
            {
                body.Append(OpenXmlCvWriter.Line(paragraph, Font, 22, bold: false, italic: false, Ink, spaceBefore: 160, indent: 0));
            }

            body.Append(new W.SectionProperties(
                new W.PageSize { Width = 11906U, Height = 16838U },
                new W.PageMargin { Top = 1134, Bottom = 1134, Left = 1134U, Right = 1134U }));
            main.Document = new W.Document(body);
            main.Document.Save();
        }

        return stream.ToArray();
    }

    /// <summary>Un paragraphe par bloc séparé d'une ligne vide ; les retours simples restent dans le paragraphe (formule de politesse).</summary>
    private static IEnumerable<string> Paragraphs(string body) =>
        body.Replace("\r\n", "\n", StringComparison.Ordinal).Split("\n\n", StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Trim().Replace('\n', ' '))
            .Where(p => p.Length > 0);

    private static W.Paragraph Right(W.Paragraph paragraph)
    {
        paragraph.ParagraphProperties!.Append(new W.Justification { Val = W.JustificationValues.Right });
        return paragraph;
    }
}