using System.Text.RegularExpressions;

using CvIa.Application.JobOffers.Ports;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobOffers.Errors;

namespace CvIa.Infrastructure.JobOffers.Reading;

/// <summary>
/// Le lecteur de Development et Test : déterministe, sans réseau. La première ligne est le poste ; « Entreprise : », « Lieu : »,
/// « Compétences : », « Diplôme : », « Expérience : », « Date limite : AAAA-MM-JJ », « Contact : » et « WhatsApp : » remplissent leur champ ; une ligne qui commence par
/// un tiret est une mission. Sans mot d'offre (poste, recrute, emploi, stage, job, hiring…) : <c>NOT_A_JOB_OFFER</c>. Une image rend une
/// fiche d'exemple. Jamais branché en production.
/// </summary>
internal sealed partial class ScriptedJobOfferReader : IJobOfferReader
{
    private static readonly string[] OfferWords = ["poste", "recrute", "emploi", "stage", "offre", "job", "hiring", "position", "vacancy"];

    public Task<JobOfferSheet> Read(JobOfferContent content, CancellationToken cancellationToken)
    {
        if (content.Image is not null)
        {
            return Task.FromResult(new JobOfferSheet(
                "Comptable", "Sotrac", "Douala", "cdi", ["Tenir la comptabilité générale"], ["Sage", "Excel"], "Licence en comptabilité",
                "2 ans", "fr", null));
        }

        var text = content.Text ?? "";
        if (!OfferWords.Any(word => text.Contains(word, StringComparison.OrdinalIgnoreCase)))
        {
            throw new NotAJobOffer();
        }

        var lines = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var english = EnglishWord().Count(text) > FrenchWord().Count(text);
        return Task.FromResult(new JobOfferSheet(
            Clip(lines.FirstOrDefault() ?? ""),
            Clip(Field(lines, "Entreprise", "Company")),
            Clip(Field(lines, "Lieu", "Location")),
            "",
            lines.Where(line => line.StartsWith('-')).Select(line => line.TrimStart('-', ' ')).Take(JobOfferSheetRules.MaxMissions).ToList(),
            Field(lines, "Compétences", "Skills").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(Clip).Take(JobOfferSheetRules.MaxSkills).ToList(),
            Clip(Field(lines, "Diplôme", "Education")),
            Clip(Field(lines, "Expérience", "Experience")),
            english ? "en" : "fr",
            DateOnly.TryParse(Field(lines, "Date limite", "Deadline"), out var deadline) ? deadline : null,
            new JobOfferContact(Field(lines, "Contact", "E-mail", "Email"), Field(lines, "WhatsApp", "Téléphone", "Phone"), "")));
    }

    private static string Field(IEnumerable<string> lines, params string[] labels) =>
        lines.Select(line => labels
                .Where(label => line.StartsWith(label, StringComparison.OrdinalIgnoreCase))
                .Select(label => line[label.Length..].TrimStart(' ', ':').Trim())
                .FirstOrDefault())
            .FirstOrDefault(value => value is not null) ?? "";

    private static string Clip(string text) => text.Length <= JobOfferSheetRules.ShortText ? text : text[..JobOfferSheetRules.ShortText];

    [GeneratedRegex(@"\b(the|and|with|you|we)\b", RegexOptions.IgnoreCase)]
    private static partial Regex EnglishWord();

    [GeneratedRegex(@"\b(le|la|les|et|avec|vous|nous)\b", RegexOptions.IgnoreCase)]
    private static partial Regex FrenchWord();
}