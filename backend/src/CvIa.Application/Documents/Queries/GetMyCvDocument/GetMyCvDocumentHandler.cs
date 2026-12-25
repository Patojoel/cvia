using System.Globalization;
using System.Text;

using CvIa.Application.Documents.Ports;
using CvIa.Application.Documents.Queries.GetMyCvLayout;
using CvIa.Application.Documents.Queries.GetMyCvStyle;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.Documents;

namespace CvIa.Application.Documents.Queries.GetMyCvDocument;

/// <summary>
/// Le modèle doit être proposé dans le pays du compte et le format connu (422) ; il faut un CV global (404). Le format retire de sa copie
/// ce qu'il ne montre pas (R2), puis le rendu se fait dans la langue demandée (R6).
/// </summary>
public sealed class GetMyCvDocumentHandler(
    IQueryDispatcher queries, IDocumentCountryReader countries, ICvDocumentSourceReader sources, ICvStyleReader styles, ICvRenderer renderer)
    : IQueryHandler<GetMyCvDocumentQuery, CvFileReadModel>
{
    public async Task<CvFileReadModel> Handle(GetMyCvDocumentQuery query, CancellationToken cancellationToken)
    {
        var country = await DocumentCountries.OfUser(query.UserId, queries, countries, cancellationToken);
        CvLayout.Check(query.Template, query.Format, [.. country.Templates]);
        var source = query.TailoredCvId is { } tailoredCvId
            ? await sources.FindTailored(query.UserId, tailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound()
            : await sources.Find(query.UserId, cancellationToken) ?? throw new GlobalCvNotFound();

        var style = await styles.Find(query.UserId, cancellationToken) ?? CvStyleSettings.Default;
        var document = query.Public is { } view ? CvPrivacy.ForPublic(source.Document, view.ShowsPhone) : source.Document;
        var printable = CvFormats.Apply(document, query.Format, query.ShowPhoto, source.Photo is not null);
        var rendering = new CvRendering(printable, printable.ShowsPhoto ? source.Photo : null, query.Template, query.Language == "en" ? "en" : "fr", style);
        var name = FileName(source.Document.Identity.FullName);
        return query.Kind switch
        {
            CvFileKind.Pdf => new CvFileReadModel(await renderer.Pdf(rendering, cancellationToken), CvFiles.Pdf, $"{name}.pdf"),
            CvFileKind.Docx => new CvFileReadModel(await renderer.Word(rendering, cancellationToken), CvFiles.Docx, $"{name}.docx"),
            _ => new CvFileReadModel(await renderer.Preview(rendering, cancellationToken), CvFiles.Png, $"{name}.png"),
        };
    }

    /// <summary>« Awa Ngono » devient « Awa_Ngono_CV » : lettres et chiffres sans accents, rien d'autre.</summary>
    public static string FileName(string fullName, string suffix = "CV")
    {
        var plain = new StringBuilder();
        foreach (var c in fullName.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            plain.Append(char.IsAsciiLetterOrDigit(c) ? c : ' ');
        }

        var words = plain.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(4);
        var name = string.Join('_', words);
        return name.Length == 0 ? suffix : $"{name}_{suffix}";
    }
}