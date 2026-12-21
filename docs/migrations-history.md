# Historique des migrations

| Date | Migration | Contenu | Cas d'usage | Destructive ? |
|---|---|---|---|---|
| 2026-12-20 | `20261220161320_Init` | Vide : crée seulement la table `__EFMigrationsHistory`, point de départ de l'historique | UC-000 (socle) | non |
| 2026-12-21 | `20261220231118_OutboxAndCountries` | Crée `countries` (6 colonnes, 2 contraintes CHECK, seed : CM actif en SMS seul ; CI, SN, NG, GH inactifs), `outbox_messages` (7 colonnes, `payload` jsonb, index partiels des messages en attente et traités) et `processed_events` (clé `(consumer, event_id)`) | UC-002 à UC-006, lot 1 (socle événements, pays, envoi) | non |
| 2026-12-21 | `20261220232810_OneTimeCodes` | Crée `one_time_codes` (7 colonnes, index `(phone_fingerprint, sent_at DESC)` et `(device_id, sent_at)`), `one_time_code_contexts` (5, FK pays en RESTRICT, CHECK canal et langue), `one_time_code_states` (5) et `one_time_code_completed_steps` (5, clé `state_id`, CHECK `confirmed` ou `rejected`). Les deux dernières ne reçoivent leurs lignes qu'au lot 3 | UC-002 (lot 2) | non |
| 2026-12-21 | `20261220234845_UsersAndSessions` | Crée `users` (5 colonnes, UNIQUE partiel sur `phone_number`, FK pays, CHECK langue), `user_registrations` (4, conditions acceptées + date + code parrain), `user_emails` (3, UNIQUE e-mail), `user_google_identities` (3, UNIQUE `google_id`), `sessions` (3, UNIQUE `(user_id, id)`), `session_states` (5, CHECK de l'étape), `session_completed_steps` (6), `session_refresh_tokens` (6, UNIQUE `token_hash`, index `(user_id, session_id, issued_at DESC)`). Clés composites `(user_id, …)` : une session ne peut pas pointer vers l'étape d'un autre utilisateur. Cascade sur la suppression du compte (RGPD). `user_emails` et `user_google_identities` ne sont écrites qu'au lot 5 (UC-004). Relue (C# et SQL) ; tableaux constants sortis des méthodes (CA1861) | UC-003 | non |
| 2026-12-21 | `20261221095342_UserEmailConfirmations` | Remplace l'index unique `ux_user_emails_email` par `ux_user_emails_verified_email` (UNIQUE sur `email` `WHERE verified_at IS NOT NULL`) et crée `user_email_confirmations` (4 colonnes : `user_id` PK et FK cascade, `token_hash` bytea UNIQUE, `sent_at`, `expires_at`). Relue (C# et SQL) ; l'index est relâché, aucune donnée n'est perdue | UC-008, UC-009 | non |

Lots 4 et 5 (UC-005, UC-006, UC-004) : aucune migration. Les quatre tables `session*` du lot 3 suffisent (INSERT d une étape, de sa fin et d un jeton ; `sessions.version` incrémentée).
Le lot 5 (UC-004) écrit dans `user_emails` et `user_google_identities`, créées au lot 3.

UC-007a (2026-12-21) : aucune migration. La langue est déjà portée par `users.ui_language` (CHECK `fr`/`en`) ; le changement met à jour cette colonne et `users.version`.
