using System.Diagnostics;
using System.Text;

using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.Infrastructure.JobCatalog.Files;

using static CvIa.IntegrationTests.JobCatalog.SourceListFiles;

namespace CvIa.IntegrationTests.JobCatalog;

/// <summary>UC-119 R2 : la lecture des listes, sur les vrais fichiers du dépôt et sur des fichiers piégés.</summary>
public sealed class SourceListFileTests
{
    private readonly SourceListFile _file = new();

    [Fact]
    public void Reads_the_first_sheet_of_the_Cameroon_list_which_names_no_country()
    {
        var rows = _file.Read(Real(Cameroon));

        Assert.Equal(100, rows.Count);
        Assert.Equal(
            new SourceListRow("MINFOPRA", "Gouvernement / administration", "https://www.minfopra.gov.cm/"), rows[0]);
        Assert.All(rows, row => Assert.Null(row.CountryCode ?? row.CountryName));
        Assert.Equal(16, rows.Count(row => row.SiteUrl == "À confirmer"));
    }

    [Fact]
    public void Reads_an_ordinary_list_with_its_recruitment_address_and_country_but_not_the_world_sites_sheet()
    {
        var rows = _file.Read(Real(Senegal));

        Assert.Equal(84, rows.Count);
        Assert.Equal(
            new SourceListRow(
                "Ministère de la Fonction publique",
                "Gouvernement, ministères et administrations",
                "https://www.fonctionpublique.gouv.sn",
                "https://emploi-fpublique.sec.gouv.sn",
                CountryCode: "SN",
                CountryName: "Sénégal"),
            rows[0]);
        Assert.DoesNotContain(rows, row => row.Name == "LinkedIn Jobs");
    }

    [Fact]
    public void Reads_the_Canada_workbook_with_the_reading_mode_it_suggests()
    {
        var rows = _file.Read(Real(CanadaExcel));

        Assert.Equal(100, rows.Count);
        Assert.Equal("Emplois GC / GC Jobs", rows[0].Name);
        Assert.Equal("https://www.canada.ca/fr/services/emplois/opportunites/gouvernement.html", rows[0].SiteUrl);
        Assert.StartsWith("https://emploisfp-psjobs", rows[0].ListUrl, StringComparison.Ordinal);
        Assert.Equal((null, "Canada", "html"), (rows[0].CountryCode, rows[0].CountryName, rows[0].Mode));
        Assert.Equal(25, rows.Count(row => row.Mode == "api"));
    }

    [Fact]
    public void Reads_the_Canada_JSON_with_the_collection_settings_and_sends_scripted_pages_to_a_browser()
    {
        var rows = _file.Read(Real(CanadaJson));

        Assert.Equal(70, rows.Count);
        Assert.All(rows, row => Assert.Equal("CA", row.CountryCode));
        Assert.Equal(("browser", "html"), (rows[0].Mode, rows[0].Platform));
        Assert.Equal(8, rows.Count(row => row.Mode == "browser"));
        Assert.Contains(rows, row => row.Platform == "workday_cxs" && row.Mode == "api" && row.RequestBody!.Contains("appliedFacets", StringComparison.Ordinal));
        Assert.Contains(rows, row => row.LinkFilter == "/emploi/");
    }

    [Fact]
    public void Reads_every_country_list_of_the_repository_within_seconds()
    {
        var lists = EveryCountryList().ToList();
        var watch = Stopwatch.StartNew();

        var rows = lists.Select(path => _file.Read(File.ReadAllBytes(path))).ToList();

        Assert.Equal(198, lists.Count);
        Assert.All(rows, list => Assert.InRange(list.Count, 1, 125));
        Assert.All(rows, list => Assert.All(list, row => Assert.False(string.IsNullOrWhiteSpace(row.Name))));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(60), watch.Elapsed.ToString());
    }

    [Fact]
    public void Refuses_the_index_of_countries_which_is_not_a_list_of_sources()
    {
        Refused(Real(CountryIndex));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Nom;URL")]
    [InlineData("<html></html>")]
    [InlineData("PK\u0003\u0004abime")]
    [InlineData("{ \"sources\": [")]
    [InlineData("{ \"autres\": [] }")]
    [InlineData("{ \"sources\": [ 1 ] }")]
    [InlineData("{ \"sources\": [], \"sources\": [] }")]
    public void Refuses_a_file_that_is_neither_a_workbook_nor_a_list_in_JSON(string content)
    {
        Refused(Encoding.UTF8.GetBytes(content));
    }

    [Fact]
    public void Refuses_a_JSON_nested_more_than_sixteen_levels_or_of_more_than_a_thousand_sources()
    {
        var deep = "{\"sources\":[{\"x\":" + new string('[', 20) + new string(']', 20) + "}]}";
        var many = "{\"sources\":[" + string.Join(',', Enumerable.Repeat("{\"nom\":\"a\"}", 1_001)) + "]}";

        Refused(Encoding.UTF8.GetBytes(deep));
        Refused(Encoding.UTF8.GetBytes(many));
    }

    [Fact]
    public void Leaves_a_formula_empty()
    {
        var rows = _file.Read(Workbook(Sheet(Header, ["Un site", "", "=HYPERLINK(\"https://piege.exemple.test\")", "CM"])));

        Assert.Equal(new SourceListRow("Un site", CountryCode: "CM"), Assert.Single(rows));
    }

    [Fact]
    public void Refuses_a_workbook_with_a_document_type_declaration_or_an_entity()
    {
        var sheet = "<!DOCTYPE w [<!ENTITY a \"aaaaaaaaaa\">]>" + Sheet(Header, ["Un site", "", "https://a.exemple.test", "CM"]);

        Refused(Workbook(sheet));
    }

    [Theory]
    [InlineData("xl/vbaProject.bin", "macro")]
    [InlineData("xl/externalLinks/externalLink1.xml", "<externalLink/>")]
    [InlineData("[Content_Types].xml", "<Types><Override ContentType=\"application/vnd.ms-excel.sheet.macroEnabled.main+xml\"/></Types>")]
    [InlineData(
        "xl/worksheets/_rels/sheet1.xml.rels",
        "<Relationships><Relationship Id=\"r9\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/externalLinkPath\" Target=\"file:///x\" TargetMode=\"External\"/></Relationships>")]
    public void Refuses_a_workbook_with_a_macro_or_an_external_link(string entry, string content)
    {
        Refused(Workbook(Sheet(Header, ["Un site", "", "https://a.exemple.test", "CM"]), (entry, content)));
    }

    [Fact]
    public void UC119_R2_a_workbook_that_unpacks_to_more_than_two_megabytes_is_refused()
    {
        var bomb = Workbook(Sheet(Header, ["Un site", "", "https://a.exemple.test", "CM"]), ("xl/media/a.bin", new string('0', 2 * 1024 * 1024)));

        Assert.InRange(bomb.Length, 1, 200_000);
        Refused(bomb);
    }

    [Fact]
    public void Refuses_a_workbook_of_more_than_two_hundred_entries()
    {
        var extras = Enumerable.Range(0, 198).Select(i => ($"xl/media/{i}.bin", "x")).ToArray();

        Refused(Workbook(Sheet(Header, ["Un site", "", "https://a.exemple.test", "CM"]), extras));
    }

    [Fact]
    public void UC119_R2_the_same_sheet_declared_under_twenty_casings_is_read_once_and_refused_quickly()
    {
        // Des lignes vides et aucun en-tête : sans dédoublonnage, la feuille serait lue en entier à chaque déclaration.
        var sheet = Sheet().Replace("<sheetData>", "<sheetData>" + string.Concat(Enumerable.Repeat("<row/>", 300_000)), StringComparison.Ordinal);
        var casings = Enumerable.Range(0, 20).Select(i => string.Concat("sheet1".Select((c, bit) =>
            (i & (1 << bit)) != 0 ? char.ToUpperInvariant(c) : c))).ToList();

        var once = Duration(WorkbookDeclaring(sheet, casings[..1]));
        var twenty = Duration(WorkbookDeclaring(sheet, casings));

        // Comparé à une seule lecture, et non à une durée fixe : un ordinateur chargé ralentit les deux.
        Assert.True(twenty < (once * 5) + TimeSpan.FromSeconds(1), $"{once} puis {twenty}");
    }

    [Fact]
    public void UC119_R2_elements_nested_without_end_are_refused()
    {
        var nested = string.Concat(Enumerable.Repeat("<a>", 100_000)) + string.Concat(Enumerable.Repeat("</a>", 100_000));
        var sheet = Sheet(Header, ["Un site", "", "https://a.exemple.test", "CM"])
            .Replace("</sheetData>", "</sheetData>" + nested, StringComparison.Ordinal);
        var watch = Stopwatch.StartNew();

        Refused(Workbook(sheet));

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), watch.Elapsed.ToString());
    }

    [Fact]
    public void Stops_at_the_thousand_and_first_row()
    {
        string[][] rows = [Header, .. Enumerable.Range(0, 1_001).Select(i => new[] { "S", "", $"https://s{i}.exemple.test", "CM" })];

        Refused(Workbook(Sheet(rows)));
    }

    private TimeSpan Duration(byte[] content)
    {
        var watch = Stopwatch.StartNew();
        Refused(content);
        return watch.Elapsed;
    }

    private void Refused(byte[] content) => Assert.Throws<JobSourceListInvalid>(() => _file.Read(content));
}