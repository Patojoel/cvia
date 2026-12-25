namespace CvIa.Infrastructure.Shared.Persistence.Migrations;

/// <summary>
/// SQL écrit à la main de la migration <c>AdminPacksAndMethods</c> (à reporter si elle est régénérée) : la copie des réglages des packs avant
/// la suppression de <c>code</c> et <c>is_featured</c>, et le chemin inverse.
/// </summary>
internal static class AdminPacksAndMethodsSql
{
    /// <summary>
    /// À exécuter après la création de <c>credit_pack_names</c> et de <c>featured_pack_id</c>, avant la suppression de <c>code</c> et
    /// <c>is_featured</c>. Les trois codes connus reçoivent leur nom dans les deux langues, les autres leur code.
    /// </summary>
    public const string CopyPackSettings = """
        INSERT INTO credit_pack_names (pack_id, language, name)
        SELECT p.id, l.language,
               left(CASE
                        WHEN p.code = 'discovery' AND l.language = 'fr' THEN 'Découverte'
                        ELSE initcap(replace(p.code, '_', ' '))
                    END, 40)
        FROM credit_packs p
        CROSS JOIN (VALUES ('fr'), ('en')) AS l(language);

        UPDATE billing_countries c
        SET featured_pack_id = p.id
        FROM credit_packs p
        WHERE p.country_code = c.country_code AND p.is_featured;
        """;

    /// <summary>
    /// Retour arrière, à exécuter tant que <c>credit_pack_names</c> et <c>featured_pack_id</c> existent : le code vient du nom anglais (ou de l'id
    /// du pack s'il ne fait pas un code valide et unique), les positions sont renumérotées pour l'index unique. L'ancien code vend tous les packs
    /// et ouvre tous les moyens : le retour s'arrête s'il en remettrait un en vente. Les noms français saisis sont perdus.
    /// </summary>
    public const string RestorePackSettings = """
        DO $$
        BEGIN
            IF EXISTS (SELECT 1 FROM credit_packs WHERE NOT is_on_sale) OR EXISTS (SELECT 1 FROM payment_methods WHERE NOT is_open) THEN
                RAISE EXCEPTION 'Un pack hors vente ou un moyen fermé redeviendrait ouvert : supprimez-le ou rouvrez-le avant le retour arrière.';
            END IF;
        END $$;

        WITH ranked AS (
            SELECT p.id,
                   p.country_code,
                   regexp_replace(lower(n.name), '[^a-z0-9_]+', '_', 'g') AS slug,
                   row_number() OVER (PARTITION BY p.country_code ORDER BY p.position, p.id) AS rank
            FROM credit_packs p
            JOIN credit_pack_names n ON n.pack_id = p.id AND n.language = 'en'
        ), coded AS (
            SELECT id, rank,
                   CASE
                       WHEN slug ~ '^[a-z][a-z0-9_]{0,31}$' AND count(*) OVER (PARTITION BY country_code, slug) = 1 THEN slug
                       ELSE 'pack_' || right(replace(id::text, '-', ''), 20)
                   END AS code
            FROM ranked
        )
        UPDATE credit_packs p
        SET code = coded.code, position = coded.rank
        FROM coded
        WHERE p.id = coded.id;

        UPDATE credit_packs p
        SET is_featured = true
        FROM billing_countries c
        WHERE c.featured_pack_id = p.id;
        """;
}