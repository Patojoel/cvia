using System.Text;

using CvIa.Application.Cv.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

using DocumentFormat.OpenXml.Packaging;

using UglyToad.PdfPig;

namespace CvIa.Infrastructure.Cv.Files;

/// <summary>UC-034 : le texte d'un PDF (PdfPig) ou d'un Word (Open XML SDK), borné ; une image passe telle quelle à l'assistant.</summary>
internal sealed class CvFileReader : ICvFileReader
{
    private const int MaxTextLength = 50_000;
    private const int MaxPdfPages = 10;

    public CvSource Read(AiJobInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (CvFiles.IsImage(input.ContentType))
        {
            return new CvSource(Text: null, input.Content, input.ContentType);
        }

        try
        {
            var text = input.ContentType switch
            {
                CvFiles.Pdf => PdfText(input.Content),
                CvFiles.Docx => WordText(input.Content),
                _ => throw new CvFileNotSupported(),
            };
            return string.IsNullOrWhiteSpace(text) ? throw new CvFileNotSupported() : new CvSource(Clip(text), Image: null, ImageContentType: null);
        }
        catch (Exception error) when (error is not CvFileNotSupported)
        {
            // Fichier abîmé, protégé ou piégé : refus métier, sans détail technique.
            throw new CvFileNotSupported();
        }
    }

    private static string PdfText(byte[] content)
    {
        using var pdf = PdfDocument.Open(content);
        var text = new StringBuilder();
        foreach (var page in pdf.GetPages().Take(MaxPdfPages))
        {
            foreach (var line in page.GetWords().GroupBy(word => Math.Round(word.BoundingBox.Bottom)).OrderByDescending(group => group.Key))
            {
                text.AppendLine(string.Join(' ', line.OrderBy(word => word.BoundingBox.Left).Select(word => word.Text)));
            }

            if (text.Length > MaxTextLength)
            {
                break;
            }
        }

        return text.ToString();
    }

    private static string WordText(byte[] content)
    {
        using var stream = new MemoryStream(content, writable: false);
        using var word = WordprocessingDocument.Open(stream, isEditable: false);
        var body = word.MainDocumentPart?.Document?.Body;
        if (body is null)
        {
            return "";
        }

        var text = new StringBuilder();
        foreach (var paragraph in body.Descendants<DocumentFormat.OpenXml.Wordprocessing.Paragraph>())
        {
            text.AppendLine(paragraph.InnerText);
            if (text.Length > MaxTextLength)
            {
                break;
            }
        }

        return text.ToString();
    }

    private static string Clip(string text) => text.Length <= MaxTextLength ? text : text[..MaxTextLength];
}