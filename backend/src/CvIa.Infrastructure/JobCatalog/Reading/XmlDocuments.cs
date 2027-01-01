using System.Text;
using System.Xml;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>Un élément d'une liste : ses enfants directs (le premier de chaque nom) et le lien Atom.</summary>
internal sealed class XmlItem(string root, string name)
{
    private readonly Dictionary<string, string?> _children = new(StringComparer.Ordinal);

    public string Root => root;

    public string Name => name;

    public string? Href { get; set; }

    public string? Child(string child) => _children.GetValueOrDefault(child);

    public bool Has(string child) => _children.ContainsKey(child);

    public void Set(string child, string? text) => _children[child] = text;
}

/// <summary>
/// Du XML venu d'un site : sans DTD ni entité, lu en flux, sans jamais tenir le document en mémoire. Imbrication, nombre d'éléments et
/// longueur d'un texte sont bornés ; le jeton est regardé pendant la lecture.
/// </summary>
internal static class XmlDocuments
{
    private const int MaxDepth = 64;
    private const int MaxItems = 50_000;

    /// <summary>Plus long qu'une adresse : coupée, elle ne vaudrait rien, elle est laissée de côté.</summary>
    private const int MaxText = 4_096;

    /// <summary>Une balise ou un texte plus longs se lisent d'un seul tenant, sans pouvoir être arrêtés.</summary>
    private const int MaxPiece = 256 * 1024;

    private static readonly XmlReaderSettings Settings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = 20 * 1024 * 1024,
        IgnoreComments = true,
    };

    /// <returns><c>false</c> : illisible.</returns>
    public static bool TryRead(byte[] content, IReadOnlyList<string> items, Action<XmlItem> found, CancellationToken cancellationToken)
    {
        if (HasGiantPiece(content))
        {
            return false;
        }

        var root = "";
        XmlItem? item = null;
        var itemDepth = 0;
        string? child = null;
        var text = new StringBuilder();
        var isTooLong = false;
        var count = 0;
        try
        {
            using var reader = XmlReader.Create(new MemoryStream(content), Settings);
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (reader.Depth > MaxDepth)
                {
                    return false;
                }

                switch (reader.NodeType)
                {
                    case XmlNodeType.Element when reader.Depth == 0:
                        root = reader.LocalName;
                        break;
                    case XmlNodeType.Element when item is null && items.Contains(reader.LocalName):
                        item = new XmlItem(root, reader.LocalName);
                        itemDepth = reader.Depth;
                        if (reader.IsEmptyElement)
                        {
                            found(item);
                            item = null;
                        }

                        break;
                    case XmlNodeType.Element when item is not null && reader.Depth == itemDepth + 1:
                        if (reader.LocalName == "link" && reader.GetAttribute("rel") is null or "alternate")
                        {
                            item.Href ??= reader.GetAttribute("href");
                        }

                        if (!item.Has(reader.LocalName))
                        {
                            if (reader.IsEmptyElement)
                            {
                                item.Set(reader.LocalName, "");
                            }
                            else
                            {
                                child = reader.LocalName;
                                text.Clear();
                                isTooLong = false;
                            }
                        }

                        break;
                    case XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace
                        when child is not null && !isTooLong:
                        var value = reader.Value;
                        isTooLong = text.Length + value.Length > MaxText;
                        if (!isTooLong)
                        {
                            text.Append(value);
                        }

                        break;
                    case XmlNodeType.EndElement when item is not null:
                        if (child is not null && reader.Depth == itemDepth + 1)
                        {
                            item.Set(child, isTooLong ? null : text.ToString());
                            child = null;
                        }
                        else if (reader.Depth == itemDepth)
                        {
                            found(item);
                            item = null;
                            if (++count >= MaxItems)
                            {
                                return true;
                            }
                        }

                        break;
                }
            }

            return true;
        }
        catch (XmlException)
        {
            return false;
        }
    }

    private static bool HasGiantPiece(ReadOnlySpan<byte> content)
    {
        while (content.Length > MaxPiece)
        {
            var next = content[1..].IndexOf((byte)'<');
            if (next is < 0 or > MaxPiece)
            {
                return true;
            }

            content = content[(next + 1)..];
        }

        return false;
    }
}