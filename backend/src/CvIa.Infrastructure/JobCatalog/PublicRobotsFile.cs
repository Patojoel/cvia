using System.Text;

using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.Infrastructure.Shared.PublicWeb;

using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobCatalog;

internal sealed class PublicRobotsFile(PublicWebClient web, IOptions<JobCatalogOptions> options) : IRobotsFile
{
    public bool IsOn => options.Value.Contact.Length > 0;

    public async Task<RobotsFile> Read(Uri page, CancellationToken cancellationToken)
    {
        try
        {
            var response = await web.Get(new Uri(page, "/robots.txt"), RobotsCheck.MaxFileBytes, cancellationToken);
            return (int?)response?.Status switch
            {
                200 => Found(response),
                404 or 410 => new RobotsFile(RobotsAnswer.Missing),
                401 or 403 or 451 => new RobotsFile(RobotsAnswer.Refused),
                _ => new RobotsFile(RobotsAnswer.Silent),
            };
        }
        catch (PublicWebHandler.AddressRefused)
        {
            throw new JobSourceLinkInvalid();
        }
    }

    // Une page web à la place du fichier est souvent un contrôle anti-robot : elle ne dit rien.
    private static RobotsFile Found(PublicWebResponse response)
    {
        var content = Encoding.UTF8.GetString(response.Body);
        return content.TrimStart('\uFEFF', ' ', '\t', '\r', '\n').StartsWith('<')
            ? new RobotsFile(RobotsAnswer.Silent)
            : new RobotsFile(RobotsAnswer.Found, content, response.IsTruncated);
    }
}