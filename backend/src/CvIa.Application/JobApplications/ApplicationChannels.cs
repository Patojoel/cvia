using CvIa.Domain.JobApplications;

namespace CvIa.Application.JobApplications;

/// <summary>Le canal en texte, en base comme dans le contrat : <c>email</c>, <c>whatsapp</c>, <c>site</c>.</summary>
public static class ApplicationChannels
{
    public static string ToText(ApplicationChannel channel) => channel.ToString().ToLowerInvariant();

    public static ApplicationChannel Parse(string text) => Enum.Parse<ApplicationChannel>(text, ignoreCase: true);
}