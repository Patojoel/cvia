-- Le compte de l'API : il lit et écrit les données, sans pouvoir changer le schéma
-- ni réécrire le journal d'administration (UC-070, RC3). Peut être relancé.
\getenv api_password CVIA_API_DB_PASSWORD
SELECT 'CREATE ROLE cvia_api LOGIN' WHERE NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'cvia_api') \gexec
ALTER ROLE cvia_api PASSWORD :'api_password';

-- D'un seul coup : à aucun moment l'API ne peut réécrire le journal d'administration.
BEGIN;
GRANT USAGE ON SCHEMA public TO cvia_api;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO cvia_api;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO cvia_api;
REVOKE UPDATE, DELETE ON admin_audit_entries, admin_audit_changes FROM cvia_api;
REVOKE INSERT, UPDATE, DELETE ON "__EFMigrationsHistory" FROM cvia_api;
COMMIT;
