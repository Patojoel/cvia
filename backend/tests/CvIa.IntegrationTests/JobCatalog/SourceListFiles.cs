using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace CvIa.IntegrationTests.JobCatalog;

/// <summary>Les vraies listes du dépôt, et des classeurs minuscules fabriqués pour les cas piégés.</summary>
internal static class SourceListFiles
{
    public const string Cameroon = "afrique/repertoire_100_sources_emploi_cameroun_cvofjob.xlsx";
    public const string Senegal = "afrique/repertoire_sources_emploi_senegal_cvofjob.xlsx";
    public const string CanadaExcel = "ameriques/repertoire_100_sources_emploi_canada_cvofjob.xlsx";
    public const string CanadaJson = "ameriques/sources_prioritaires_canada_cvofjob.json";
    public const string CountryIndex = "00_index_pays.xlsx";

    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static readonly string[] Header = ["Nom de la source", "Catégorie", "URL / point d'accès", "Code pays"];

    public static string Directory
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !System.IO.Directory.Exists(Path.Combine(directory.FullName, "offersexcel")))
            {
                directory = directory.Parent;
            }

            return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException("offersexcel"), "offersexcel");
        }
    }

    public static byte[] Real(string path) => File.ReadAllBytes(Path.Combine(Directory, path));

    public static IEnumerable<string> EveryCountryList() => System.IO.Directory
        .EnumerateFiles(Directory, "*.xlsx", SearchOption.AllDirectories)
        .Where(path => Path.GetFileName(path) != CountryIndex);

    /// <summary>Une ligne XML par ligne de cellules <c>inlineStr</c> ; une valeur qui commence par « = » devient une formule.</summary>
    public static string Sheet(params string[][] rows)
    {
        var xml = new StringBuilder($"<worksheet xmlns=\"{Main}\"><sheetData>");
        for (var row = 0; row < rows.Length; row++)
        {
            xml.Append(CultureInfo.InvariantCulture, $"<row r=\"{row + 1}\">");
            for (var column = 0; column < rows[row].Length; column++)
            {
                var value = rows[row][column];
                var reference = $"{(char)('A' + column)}{row + 1}";
                xml.Append(value.StartsWith('=')
                    ? $"<c r=\"{reference}\" t=\"str\"><f>{SecurityElement.Escape(value[1..])}</f><v>https://cache.exemple.test</v></c>"
                    : $"<c r=\"{reference}\" t=\"inlineStr\"><is><t>{SecurityElement.Escape(value)}</t></is></c>");
            }

            xml.Append("</row>");
        }

        return xml.Append("</sheetData></worksheet>").ToString();
    }

    public static byte[] Workbook(string sheet, params (string Name, string Content)[] others) => Zip(
    [
        ("xl/workbook.xml", $"<workbook xmlns=\"{Main}\" xmlns:r=\"{Relationships}\"><sheets><sheet name=\"S\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>"),
        ("xl/_rels/workbook.xml.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
            + $"<Relationship Id=\"rId1\" Type=\"{Relationships}/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>"),
        ("xl/worksheets/sheet1.xml", sheet),
        .. others,
    ]);

    /// <summary>Un classeur dont les feuilles déclarées visent le même fichier, chaque cible écrite à sa façon.</summary>
    public static byte[] WorkbookDeclaring(string sheet, IReadOnlyList<string> targets) => Zip(
    [
        ("xl/workbook.xml", $"<workbook xmlns=\"{Main}\" xmlns:r=\"{Relationships}\"><sheets>"
            + string.Concat(targets.Select((_, i) => $"<sheet name=\"S{i}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>")) + "</sheets></workbook>"),
        ("xl/_rels/workbook.xml.rels", "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">"
            + string.Concat(targets.Select((target, i) => $"<Relationship Id=\"rId{i + 1}\" Type=\"{Relationships}/worksheet\" Target=\"worksheets/{target}.xml\"/>"))
            + "</Relationships>"),
        ("xl/worksheets/sheet1.xml", sheet),
    ]);

    public static byte[] Zip(IReadOnlyList<(string Name, string Content)> entries)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name, CompressionLevel.SmallestSize).Open());
                writer.Write(content);
            }
        }

        return buffer.ToArray();
    }
}