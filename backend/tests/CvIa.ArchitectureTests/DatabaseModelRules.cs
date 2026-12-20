using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace CvIa.ArchitectureTests;

/// <summary>
/// Lit le modèle EF Core d'un DbContext et liste ce qui enfreint les règles des tables
/// (backend/CLAUDE.md §I.8). Une exception se demande au user et se note dans docs/domains.md.
/// </summary>
internal static class DatabaseModelRules
{
    private const int MaxColumns = 7;

    public static List<string> Violations(DbContext db)
    {
        var model = db.GetService<IDesignTimeModel>().Model;
        var violations = new List<string>();

        foreach (var table in model.GetEntityTypes().GroupBy(TableOf))
        {
            var columns = table
                .SelectMany(entity => entity.GetProperties().Select(property => property.GetColumnName(table.Key)))
                .Distinct()
                .ToList();

            if (columns.Count > MaxColumns)
            {
                violations.Add($"{table.Key.Name} : {columns.Count} colonnes ({MaxColumns} au plus)");
            }

            foreach (var column in columns.Where(IsStatus))
            {
                violations.Add($"{table.Key.Name}.{column} : statut stocké (utiliser _states et _completed_steps)");
            }

            foreach (var key in table.SelectMany(KeyProperties).Where(key => key.ValueGenerated != ValueGenerated.Never))
            {
                violations.Add($"{table.Key.Name}.{key.GetColumnName(table.Key)} : clé générée par la base (ValueGeneratedNever attendu)");
            }
        }

        return violations;
    }

    private static StoreObjectIdentifier TableOf(IEntityType entity) =>
        StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());

    private static bool IsStatus(string? column) =>
        column is "status" || (column?.EndsWith("_status", StringComparison.Ordinal) ?? false);

    private static IEnumerable<IProperty> KeyProperties(IEntityType entity) =>
        entity.FindPrimaryKey()?.Properties ?? [];
}