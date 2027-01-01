using System.IO.Compression;
using System.Text;
using System.Xml;

using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;

namespace CvIa.Infrastructure.JobCatalog.Files;

/// <summary>
/// Le classeur est décompressé en mémoire, en comptant les octets réellement sortis, puis lu cellule par cellule. Une seule feuille :
/// la première dont l'en-tête est reconnu. Macros et liens vers d'autres classeurs sont refusés ; une formule ne vaut rien ; ni DTD ni
/// entité. Aucune bibliothèque Office : elle pourrait lire le fichier autrement que le contrôle qui le précède.
/// </summary>
internal static class XlsxSourceList
{
    private const int MaxEntries = 200;
    private const int MaxUnpackedBytes = 2 * 1024 * 1024;

    // Un vrai classeur ne dépasse pas une dizaine de niveaux.
    private const int MaxDepth = 32;
    private const int MaxColumns = 64;
    private const int MaxSheets = 20;

    private static readonly string[] NameColumns = ["Nom de la source", "Nom officiel du site ou organisme"];
    private static readonly string[] CategoryColumns = ["Catégorie", "Catégorie de source"];
    private static readonly string[] SiteColumns = ["URL / point d'accès", "URL officielle"];
    private static readonly string[] ListColumns = ["URL directe de la rubrique recrutement"];
    private static readonly string[] ModeColumns = ["Méthode de collecte envisageable"];
    private static readonly string[] CountryCodeColumns = ["Code pays"];
    private static readonly string[] CountryNameColumns = ["Pays"];

    private static readonly string[] ForbiddenRelationships = ["/externalLink", "/externalLinkPath", "/vbaProject", "/oleObject"];

    public static IReadOnlyList<SourceListRow> Read(byte[] content)
    {
        var parts = Unpack(content);
        ThrowIfActive(parts);
        var shared = SharedStrings(parts);
        foreach (var sheet in Sheets(parts))
        {
            if (ReadSheet(sheet, shared) is { } rows)
            {
                return rows;
            }
        }

        throw new JobSourceListInvalid();
    }

    private static Dictionary<string, byte[]> Unpack(byte[] content)
    {
        using var stream = new MemoryStream(content, writable: false);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        if (zip.Entries.Count > MaxEntries)
        {
            throw new JobSourceListInvalid();
        }

        var parts = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var buffer = new byte[81_920];
        var unpacked = 0;
        foreach (var entry in zip.Entries)
        {
            using var source = entry.Open();
            using var part = new MemoryStream();
            int read;
            while ((read = source.Read(buffer)) > 0)
            {
                // La taille annoncée par le fichier ne prouve rien : on compte ce qui sort.
                unpacked += read;
                if (unpacked > MaxUnpackedBytes)
                {
                    throw new JobSourceListInvalid();
                }

                part.Write(buffer, 0, read);
            }

            if (!parts.TryAdd(entry.FullName, part.ToArray()))
            {
                throw new JobSourceListInvalid();
            }
        }

        return parts;
    }

    private static void ThrowIfActive(Dictionary<string, byte[]> parts)
    {
        foreach (var (name, bytes) in parts)
        {
            if (name.Contains("vbaProject", StringComparison.OrdinalIgnoreCase)
                || name.Contains("externalLink", StringComparison.OrdinalIgnoreCase)
                || (name.EndsWith(".rels", StringComparison.OrdinalIgnoreCase)
                    && Attributes(bytes, "Relationship", "Type").Any(type => ForbiddenRelationships.Any(end => type.EndsWith(end, StringComparison.OrdinalIgnoreCase))))
                || (name.Equals("[Content_Types].xml", StringComparison.OrdinalIgnoreCase)
                    && Attributes(bytes, "Override", "ContentType").Concat(Attributes(bytes, "Default", "ContentType"))
                        .Any(type => type.Contains("macroEnabled", StringComparison.OrdinalIgnoreCase) || type.Contains("vbaProject", StringComparison.OrdinalIgnoreCase))))
            {
                throw new JobSourceListInvalid();
            }
        }
    }

    /// <summary>Les feuilles, dans l'ordre du classeur.</summary>
    private static IEnumerable<byte[]> Sheets(Dictionary<string, byte[]> parts)
    {
        var targets = new Dictionary<string, string>(StringComparer.Ordinal);
        using (var relations = Open(parts["xl/_rels/workbook.xml.rels"]))
        {
            while (relations.Read())
            {
                if (relations.NodeType == XmlNodeType.Element && relations.LocalName == "Relationship"
                    && relations.GetAttribute("Id") is { } id && relations.GetAttribute("Target") is { } target)
                {
                    targets[id] = target.StartsWith('/') ? target[1..] : $"xl/{target}";
                }
            }
        }

        var ids = new List<string>();
        using (var workbook = Open(parts["xl/workbook.xml"]))
        {
            while (workbook.Read())
            {
                if (workbook.NodeType == XmlNodeType.Element && workbook.LocalName == "sheet"
                    && workbook.GetAttribute("id", "http://schemas.openxmlformats.org/officeDocument/2006/relationships") is { } id)
                {
                    ids.Add(id);
                }
            }
        }

        // Une même feuille déclarée des milliers de fois serait relue autant de fois.
        return ids.Select(id => targets[id]).Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxSheets).Select(target => parts[target]);
    }

    private static List<string> SharedStrings(Dictionary<string, byte[]> parts)
    {
        var strings = new List<string>();
        if (!parts.TryGetValue("xl/sharedStrings.xml", out var bytes))
        {
            return strings;
        }

        using var reader = Open(bytes);
        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "si")
            {
                using var item = reader.ReadSubtree();
                strings.Add(Text(item));
            }
        }

        return strings;
    }

    /// <returns><c>null</c> si l'en-tête de la feuille n'est pas celui d'une liste de sources.</returns>
    private static List<SourceListRow>? ReadSheet(byte[] sheet, List<string> shared)
    {
        using var reader = Open(sheet);
        Columns? columns = null;
        var rows = new List<SourceListRow>();
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "row")
            {
                continue;
            }

            using var row = reader.ReadSubtree();
            var cells = Cells(row, shared);
            if (cells.Count == 0)
            {
                continue;
            }

            if (columns is null)
            {
                columns = Columns.Of(cells);
                if (columns is null)
                {
                    return null;
                }
            }
            else if (columns.Row(cells) is { } source)
            {
                if (rows.Count == JobSourceList.MaxRows)
                {
                    throw new JobSourceListInvalid();
                }

                rows.Add(source);
            }
        }

        return columns is null ? null : rows;
    }

    private static Dictionary<int, string> Cells(XmlReader row, List<string> shared)
    {
        var cells = new Dictionary<int, string>();
        var column = -1;
        while (row.Read())
        {
            if (row.NodeType != XmlNodeType.Element || row.LocalName != "c")
            {
                continue;
            }

            column = ColumnOf(row.GetAttribute("r")) ?? column + 1;
            var type = row.GetAttribute("t");
            using var cell = row.ReadSubtree();
            if (column < MaxColumns && Value(cell, type, shared) is { Length: > 0 } value)
            {
                cells[column] = value;
            }
        }

        return cells;
    }

    // « AB12 » : la 28e colonne, soit 27.
    private static int? ColumnOf(string? reference)
    {
        var column = 0;
        foreach (var letter in (reference ?? "").TakeWhile(char.IsAsciiLetterUpper))
        {
            column = Math.Min((column * 26) + (letter - 'A' + 1), MaxColumns + 1);
        }

        return column == 0 ? null : column - 1;
    }

    private static string? Value(XmlReader cell, string? type, List<string> shared)
    {
        var value = new StringBuilder();
        var isFormula = false;
        cell.Read();
        while (!cell.EOF)
        {
            if (cell.NodeType == XmlNodeType.Element && cell.LocalName == "f")
            {
                isFormula = true;
                cell.Skip();
            }
            else if (cell.NodeType == XmlNodeType.Element && cell.LocalName == "rPh")
            {
                cell.Skip();
            }
            else if (cell.NodeType == XmlNodeType.Element && cell.LocalName is "v" or "t")
            {
                Append(value, cell.ReadElementContentAsString());
            }
            else
            {
                cell.Read();
            }
        }

        if (isFormula)
        {
            return null;
        }

        return type == "s" ? shared[int.Parse(value.ToString(), System.Globalization.CultureInfo.InvariantCulture)] : value.ToString();
    }

    /// <summary>Le texte d'une chaîne partagée, sans la prononciation.</summary>
    private static string Text(XmlReader item)
    {
        var text = new StringBuilder();
        item.Read();
        while (!item.EOF)
        {
            if (item.NodeType == XmlNodeType.Element && item.LocalName == "rPh")
            {
                item.Skip();
            }
            else if (item.NodeType == XmlNodeType.Element && item.LocalName == "t")
            {
                Append(text, item.ReadElementContentAsString());
            }
            else
            {
                item.Read();
            }
        }

        return text.ToString();
    }

    private static void Append(StringBuilder text, string part) =>
        text.Append(part.AsSpan(0, Math.Min(part.Length, SourceListFile.MaxValueLength - text.Length)));

    private static IEnumerable<string> Attributes(byte[] part, string element, string attribute)
    {
        using var reader = Open(part);
        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == element && reader.GetAttribute(attribute) is { } value)
            {
                yield return value;
            }
        }
    }

    private static XmlReader Open(byte[] part)
    {
        using (var depths = Create(part))
        {
            while (depths.Read())
            {
                if (depths.Depth > MaxDepth)
                {
                    throw new JobSourceListInvalid();
                }
            }
        }

        return Create(part);
    }

    private static XmlReader Create(byte[] part) => XmlReader.Create(
        new MemoryStream(part, writable: false),
        new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = MaxUnpackedBytes,
            CloseInput = true,
        });

    private sealed record Columns(int Name, int? Category, int Site, int? List, int? Mode, int? CountryCode, int? CountryName)
    {
        public static Columns? Of(Dictionary<int, string> header)
        {
            int? Find(string[] titles) => header
                .Where(cell => titles.Contains(cell.Value.Trim().Replace('’', '\''), StringComparer.OrdinalIgnoreCase))
                .Select(cell => (int?)cell.Key)
                .FirstOrDefault();

            return Find(NameColumns) is { } name && Find(SiteColumns) is { } site
                ? new Columns(
                    name, Find(CategoryColumns), site, Find(ListColumns), Find(ModeColumns), Find(CountryCodeColumns), Find(CountryNameColumns))
                : null;
        }

        public SourceListRow? Row(Dictionary<int, string> cells)
        {
            string? At(int? column) =>
                column is { } index && cells.GetValueOrDefault(index)?.Trim() is { Length: > 0 } value ? value : null;

            var row = new SourceListRow(
                At(Name),
                At(Category),
                At(Site),
                At(List),
                ModeOf(At(Mode)),
                CountryCode: At(CountryCode),
                CountryName: At(CountryName));

            // Une ligne sans nom ni adresse n'est pas une source : un numéro seul, une note sous le tableau.
            return row.Name is null && row.SiteUrl is null ? null : row;
        }

        private static string? ModeOf(string? method) => method switch
        {
            "HTML public" => SourceModes.Html,
            "API" => SourceModes.Api,
            "Sitemap" => SourceModes.Sitemap,
            "RSS" => SourceModes.Rss,
            "Collecte manuelle" or "Alertes e-mail" => SourceModes.Manual,
            _ => null,
        };
    }
}