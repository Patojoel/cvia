using System.Text.Json;

namespace CvIa.Application.JobSearches.Jobs;

/// <summary>L'entrée de la tâche <c>offers.search</c> : la recherche à faire, relue en base.</summary>
public sealed record JobSearchInput(Guid SearchId)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}