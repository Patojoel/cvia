namespace CvIa.IntegrationTests.JobCatalog;

/// <summary>Un vrai site, un site tenu par un inconnu, et ce qu'ils publient.</summary>
internal static class HostilePages
{
    public const string Real = "a.nuit.test";
    public const string Evil = "b.nuit.test";
    public const string Fresh = "\"datePosted\":\"2027-01-08\",";

    public static string Page(
        string title, string company, string town, string text, string? email = null, string dates = Fresh, string? phone = null) =>
        "<html><head><script type=\"application/ld+json\">{\"@type\":\"JobPosting\",\"title\":\"" + title
        + "\",\"hiringOrganization\":{\"name\":\"" + company + "\"},\"jobLocation\":{\"address\":{\"addressLocality\":\"" + town
        + "\"}}," + dates + "\"applicationContact\":{\"email\":\"" + email + "\",\"telephone\":\"" + phone + "\"}}</script></head><body><h1>"
        + title + "</h1><p>" + company + "</p><p>" + town + "</p><p>" + text + "</p><p>" + email + "</p><p>" + phone + "</p></body></html>";

    public static void Post(NightFixture night, string host, string page, string listed = "Comptable", string path = "/job/1")
    {
        night.Site.Feed(host, (path, listed));
        night.Site.Pages[$"https://{host}{path}"] = page;
    }

    public static Task<string> Base(NightFixture night) => night.Text("""
        SELECT coalesce(string_agg(concat_ws(' / ', c.sheet ->> 'title', p.posted_on, p.visible_until, coalesce(k.email, k.phone, 'sans contact')),
            ' ; ' ORDER BY c.sheet ->> 'title'), 'vide')
        FROM job_postings p JOIN job_posting_contents c ON c.posting_id = p.id LEFT JOIN job_posting_contacts k ON k.posting_id = p.id
        """);

    public static async Task Nights(NightFixture night, int count)
    {
        for (var n = 0; n < count; n++)
        {
            await night.Night();
            night.NextNight();
        }
    }
}