---
name: ef-query
description: "Écriture des lectures (QueryHandlers) du backend .NET + PostgreSQL : une seule table = LINQ EF Core AsNoTracking avec projection, deux tables ou plus = SQL pur paramétré (Database.SqlQuery interpolé), toujours derrière un port de lecture implémenté dans Infrastructure. Couvre index, pagination keyset, rapport EXPLAIN. À charger avant d'écrire, relire ou optimiser une query. Complète le skill officiel dotnet-data:optimizing-ef-core-queries."
---

# Lectures : LINQ EF Core ou SQL pur

> Références : `backend/CLAUDE.md` §I.2.B. Statut courant d'un objet : skill `table-design`. Pour toute revue de performance EF Core (N+1, tracking, matérialisation, `Include`, paramétrage), charge aussi le skill officiel `dotnet-data:optimizing-ef-core-queries`.

## Choisir

| La query lit… | Implémentation | Fichier |
|---|---|---|
| **une seule table** | **LINQ** : `AsNoTracking()`, `Where`, `Select` vers le read model | `Ef<UseCase>Reader.cs` |
| **deux tables ou plus** (jointure, sous-requête, statut courant) | **SQL pur** : `db.Database.SqlQuery<Row>($"…")` | `Sql<UseCase>Reader.cs` |

- `Include`, une navigation dans un `Select` ou deux requêtes assemblées en C# **sont des jointures** : SQL pur.
- On ne mélange pas les deux dans un même reader. Si une seconde table arrive, on réécrit en SQL et on renomme le fichier.

## Où

```
Application/Cv/Queries/ListTailoredCvs/
  ListTailoredCvsQuery.cs        # sealed record : IQuery<TailoredCvListReadModel>
  TailoredCvListReadModel.cs     # sealed record
  IListTailoredCvsReader.cs      # port
  ListTailoredCvsHandler.cs      # appelle le port, retourne le read model
Infrastructure/Cv/Readers/
  SqlListTailoredCvsReader.cs    # ou Ef…Reader.cs
```

Le handler ne connaît ni EF ni le SQL : passer de l'un à l'autre ne change que l'adapter.

```csharp
// Une table : LINQ
internal sealed class EfListCreditPacksReader(CvIaDbContext db) : IListCreditPacksReader
{
    public async Task<IReadOnlyList<CreditPackReadModel>> List(string countryCode, CancellationToken ct) =>
        await db.CreditPacks
            .AsNoTracking()
            .Where(p => p.CountryCode == countryCode && p.IsActive)
            .OrderBy(p => p.Credits)
            .Select(p => new CreditPackReadModel(p.Id, p.Name, p.Credits, p.PriceMinor, p.Currency))
            .ToListAsync(ct);
}

// Deux tables ou plus : SQL pur, interpolé donc paramétré
internal sealed class SqlListTailoredCvsReader(CvIaDbContext db) : IListTailoredCvsReader
{
    public async Task<IReadOnlyList<TailoredCvListItem>> List(Guid userId, Guid? after, int limit, CancellationToken ct) =>
        await db.Database.SqlQuery<TailoredCvListItem>($"""
            SELECT t.id, t.title, o.job_title, o.company, s.match_score_after AS score, t.id AS cursor
            FROM tailored_cvs t
            JOIN job_offers o ON o.id = t.job_offer_id
            LEFT JOIN tailored_cv_scores s ON s.tailored_cv_id = t.id
            WHERE t.user_id = {userId} AND t.deleted_at IS NULL
              AND ({after} IS NULL OR t.id < {after})
            ORDER BY t.id DESC
            LIMIT {limit}
            """).ToListAsync(ct);
}
```

## Règles communes

1. **`user_id` filtré dès l'entrée**, dans chaque `WHERE`, chaque CTE et chaque jointure sur une table d'utilisateur. Exception : les données de référence (pays, packs, modèles) et le cache d'offres partagé (R12, partie publique seulement).
2. **Projection minimale** : colonnes listées, jamais `SELECT *`, jamais un `Record` EF ni un agrégat en sortie.
3. **Lecture pure**, sans aucune écriture. `AsNoTracking()` sur toute lecture LINQ qui matérialise des entités.
4. **Jamais de requête dans une boucle** (N+1), jamais de lazy loading. On agrège en SQL (`json_agg`, `LATERAL`, `DISTINCT ON`).
5. **Pagination par clé** (keyset) pour une liste qui grandit (CV adaptés, historique des crédits) : `WHERE id < @after ORDER BY id DESC LIMIT n`. `Skip`/`Take` est toléré pour une petite liste bornée, et par `PageRequest` pour un écran à pages numérotées (exception mesurée, `docs/domains.md`).
6. Les `CancellationToken` sont transmis jusqu'à `ToListAsync(ct)`.

## Règles du SQL pur

- `SqlQuery<T>($"… {valeur}")`, `FromSql($"…")` et `ExecuteSql($"…")` transforment chaque `{valeur}` en paramètre lié.
- **Piège** : `SqlQueryRaw`, `FromSqlRaw` et `ExecuteSqlRaw` avec une chaîne **construite** (`$"…"` passé en `string`, `+`, `string.Format`) injectent le texte **sans échappement**. Ils sont **interdits** avec une valeur venue de l'extérieur. Un tri dynamique passe par une liste blanche de fragments constants.
- Les colonnes du type `T` correspondent aux alias SQL. `T` est un `sealed record` dont les noms correspondent en `snake_case`.
- Liste d'ids : `= ANY({ids})`, avec `ids` en `Guid[]`.
- Pas de fonction sur une colonne indexée dans le `WHERE` sans index d'expression.
- Index composite : `user_id` d'abord, puis les égalités, puis le tri. Index partiel pour un filtre constant (`WHERE deleted_at IS NULL`).

## Test

**E2E uniquement, écrit avant la query** : la réponse attendue **et** un autre utilisateur qui ne voit rien.

## Rapport d'analyse (obligatoire)

1. Le choix LINQ ou SQL, et pourquoi (nombre de tables).
2. La structure : CTE, jointures, filtres. Le SQL émis par LINQ s'obtient par `ToQueryString()`.
3. Les index **vérifiés sur la vraie base**, jamais supposés :
   ```bash
   docker compose -f backend/compose.yml exec postgres psql -U cvia -d cvia -c \
     "SELECT tablename, indexname, indexdef FROM pg_indexes WHERE tablename IN ('tailored_cvs');"
   docker compose -f backend/compose.yml exec postgres psql -U cvia -d cvia -c \
     "EXPLAIN (ANALYZE, BUFFERS) <requête avec des valeurs réalistes>;"
   ```
   Mesure sur un volume réaliste (`generate_series`) : un plan sur 10 lignes ne prouve rien. Présente un tableau colonne | index existant | recommandation.
4. Une synthèse 🔴 Critique / 🟡 Important / 🟠 Mineur, avec l'impact.

Pour une query LINQ sur une table, les points 1 et 3 suffisent. Un index manquant se déclare dans la configuration EF (`HasIndex`), avec une migration générée, relue, puis **appliquée seulement en local** (ailleurs, avec l'accord du user).

## Checklist

- [ ] Une table = LINQ `AsNoTracking`, plusieurs = SQL pur ? Nom du fichier cohérent ?
- [ ] Port dans `Application`, implémentation dans `Infrastructure` ?
- [ ] `user_id` dans chaque filtre et chaque jointure ?
- [ ] Aucun `*Raw` avec une valeur venue de l'extérieur ?
- [ ] E2E écrit d'abord, cas « autre utilisateur » compris ?
- [ ] Rapport avec index et `EXPLAIN` réellement exécutés ?
