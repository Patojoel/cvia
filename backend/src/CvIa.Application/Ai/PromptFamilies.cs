using CvIa.Domain.Ai;

namespace CvIa.Application.Ai;

/// <summary>UC-084 : le catalogue livré. Chaque module enregistre ses versions ; les enregistrements d'une même famille s'ajoutent.</summary>
public static class PromptFamilies
{
    public static IReadOnlyList<PromptFamily> All(IEnumerable<PromptFamily> registered) =>
        [.. registered.GroupBy(f => f.Name)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new PromptFamily(g.Key, [.. g.SelectMany(f => f.Versions)]))];

    public static PromptFamily? Find(IEnumerable<PromptFamily> registered, string name) =>
        All(registered).FirstOrDefault(f => f.Name == name);
}