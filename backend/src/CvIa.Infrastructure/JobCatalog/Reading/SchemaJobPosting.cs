using System.Text.Json;

using AngleSharp.Dom;

using CvIa.Domain.JobCatalog;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>Le bloc <c>JobPosting</c> de schema.org, écrit pour les moteurs de recherche : ses champs se lisent sans IA.</summary>
internal static class SchemaJobPosting
{
    private const int MaxNodes = 200;

    public static PostingDraft? In(IDocument page)
    {
        foreach (var script in page.QuerySelectorAll("script[type='application/ld+json']"))
        {
            try
            {
                using var document = JsonDocument.Parse(script.TextContent, new JsonDocumentOptions { MaxDepth = 32 });
                if (Find(document.RootElement) is { } posting)
                {
                    // La langue dite par le bloc, sinon par la page : la même annonce en deux langues se reconnaît (UC-120 R9).
                    var language = Text(posting, "inLanguage") ?? page.DocumentElement?.GetAttribute("lang");
                    return Draft(posting) with
                    {
                        Language = language?.StartsWith("en", StringComparison.OrdinalIgnoreCase) == true ? "en" : "fr",
                    };
                }
            }
            catch (Exception error) when (error is JsonException or InvalidOperationException)
            {
                // Un bloc mal écrit : la page sera lue autrement.
            }
        }

        return null;
    }

    private static JsonElement? Find(JsonElement root)
    {
        var waiting = new Queue<JsonElement>([root]);
        for (var seen = 0; seen < MaxNodes && waiting.TryDequeue(out var node); seen++)
        {
            if (node.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in node.EnumerateArray())
                {
                    waiting.Enqueue(item);
                }
            }
            else if (node.ValueKind == JsonValueKind.Object)
            {
                if (Texts(node, "@type").Contains("JobPosting"))
                {
                    return node;
                }

                if (node.TryGetProperty("@graph", out var graph))
                {
                    waiting.Enqueue(graph);
                }
            }
        }

        return null;
    }

    private static PostingDraft Draft(JsonElement posting)
    {
        var address = Object(Object(posting, "jobLocation"), "address");
        var contact = Object(posting, "applicationContact");
        var employment = Texts(posting, "employmentType").ToList();
        return new PostingDraft(
            Title: Text(posting, "title"),
            Company: Text(Object(posting, "hiringOrganization"), "name") ?? Text(posting, "hiringOrganization"),
            Location: Text(address, "addressLocality"),
            ContractType: employment.Contains("INTERN") ? "internship"
                : employment.Contains("TEMPORARY") ? "temporary"
                : employment.Contains("CONTRACTOR") ? "freelance"
                : null,
            Salary: Text(Object(posting, "baseSalary"), "value") ?? Text(posting, "baseSalary"),
            PostedOn: Text(posting, "datePosted"),
            Deadline: Text(posting, "validThrough"),
            IsRemote: Text(posting, "jobLocationType") == "TELECOMMUTE",
            Email: Text(contact, "email") ?? Text(Object(posting, "hiringOrganization"), "email"),
            Phone: Text(contact, "telephone"),
            IsStructured: true,
            Country: Text(address, "addressCountry") ?? Text(Object(address, "addressCountry"), "name"));
    }

    // Un objet, ou le premier d'une liste.
    private static JsonElement Object(JsonElement parent, string name)
    {
        if (parent.ValueKind != JsonValueKind.Object || !parent.TryGetProperty(name, out var value))
        {
            return default;
        }

        return value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().FirstOrDefault() : value;
    }

    private static string? Text(JsonElement parent, string name) =>
        parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static IEnumerable<string> Texts(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var value))
        {
            return [];
        }

        return value.ValueKind == JsonValueKind.String ? [value.GetString()!]
            : value.ValueKind == JsonValueKind.Array
                ? [.. value.EnumerateArray().Where(v => v.ValueKind == JsonValueKind.String).Select(v => v.GetString()!)]
                : [];
    }
}