using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;

namespace CvIa.Infrastructure.JobSearches.Providers;

/// <summary>
/// La recherche de Development et Test : déterministe, sans réseau. Quatre annonces fictives, dont une très courte et une en double ; rien pour
/// « couturier ». Une autre recherche donne d'autres adresses ; à distance, toutes le sont sauf la dernière. Jamais branchée en production.
/// </summary>
internal sealed class ScriptedJobSearchProvider(TimeProvider clock) : IJobSearchProvider
{
    public int MonthlySearches => int.MaxValue;

    public Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken)
    {
        if (query.Job.Contains("couturier", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<IReadOnlyList<FoundPosting>>([]);
        }

        var town = query.Town.Length > 0 ? query.Town : query.CountryCode is "CM" or "" ? "Douala" : Places.CountryOf(query.CountryCode);
        var site = $"https://emplois.exemple.test/{Uri.EscapeDataString(query.Job.ToLowerInvariant())}-{Uri.EscapeDataString(town.ToLowerInvariant())}/";
        var full = $"""
            Le Groupe Exemple recrute pour son équipe de {town}.
            Missions :
            - Tenir les dossiers du service et préparer les documents du mois
            - Répondre aux demandes des clients et suivre leur règlement
            - Préparer un point chaque semaine pour le responsable
            Profil : une première expérience de 2 ans, la maîtrise d'Excel et de Sage, le sens de l'organisation.
            Envoyez votre candidature à recrutement@groupe-exemple.test avant la fin du mois.
            """;
        return Task.FromResult<IReadOnlyList<FoundPosting>>(
        [
            Posting("Chauffeur livreur", "Transports Exemple", town, full.Replace("Excel et de Sage", "la conduite en ville", StringComparison.Ordinal), 2, site + "chauffeur", query.IsRemote),
            Posting(query.Job, "Groupe Exemple", town, full, 6, site + "metier", query.IsRemote),
            Posting(query.Job, "Groupe Exemple", town, full[..200], 6, site + "metier-copie", query.IsRemote),
            Posting("Agent administratif", "Cabinet Exemple", town, "Cabinet cherche un agent administratif à l'aise avec Excel. Poste à pourvoir vite, à temps plein.", 9, site + "agent", isRemote: false),
        ]);
    }

    private FoundPosting Posting(string title, string company, string town, string text, int daysAgo, string url, bool isRemote) => new(
        title, company, town, text, [url], DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime).AddDays(-daysAgo), ExpiresOn: null, isRemote);
}