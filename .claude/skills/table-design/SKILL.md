---
name: table-design
description: "Règles de construction des tables PostgreSQL du backend (EF Core) : 7 colonnes maximum, cycle de vie séparé en table des intentions (_states) et table des étapes terminées (_completed_steps), statut déduit et jamais stocké, propriété par user_id, grand livre de crédits immuable, jsonb limité. À charger avant de créer ou modifier une table, un *Record / *RecordConfiguration ou une migration, et avant de concevoir un agrégat qui a plusieurs statuts."
---

# Construire une table

> Références : `backend/CLAUDE.md` §I.8. Lecture : skill `ef-query`. Le modèle de données du PRD (§9) est une **intention** qu'on découpe selon ces règles.

## Règle 1 : 7 colonnes maximum

Tout compte : `id`, `user_id`, `version`, les dates et les clés étrangères. Au-delà, la table mélange deux sujets : **découpe-la**.

| Au lieu de `TailoredCvs` (PRD, 14 champs) | Colonnes |
|---|---|
| `tailored_cvs` | id, user_id, job_offer_id, master_cv_version_id, title, version, deleted_at |
| `tailored_cv_contents` | tailored_cv_id, content (jsonb), schema_version, language, template_id |
| `tailored_cv_scores` | tailored_cv_id, match_score_before, match_score_after, gaps (jsonb) |
| `tailored_cv_payments` | tailored_cv_id, credit_entry_id, paid_at |

- Découpe par **sujet qui change ensemble**, pas au hasard pour tenir dans 7.
- Dans une table 1-1, la clé primaire **est** l'id du parent (`tailored_cv_id`), pas un nouvel id. Côté EF, ce sont des `Record` distincts liés par `HasOne().WithOne().HasForeignKey<>()`.
- Ces tables appartiennent au même agrégat : un seul repository, une seule transaction, une seule `version` (celle de la racine).
- `jsonb` est **permis** pour le contenu d'un CV (document versionné par `schema_version`), une offre extraite, des écarts de score et le corps brut d'un webhook. Il est **interdit** comme fourre-tout pour tenir dans 7 colonnes.
- `created_at` et `updated_at` ne s'ajoutent que si quelqu'un les lit. L'UUID v7 est déjà trié par date de création.

## Règle 2 : plusieurs statuts = deux tables de plus

Dès qu'un objet passe par **plusieurs statuts**, il n'a **pas** de colonne `status`. On sépare ce qui est **demandé** de ce qui est **fait**.

| Table | Contient | Exemple |
|---|---|---|
| `<x>s` | l'objet, sans statut | `ai_jobs`, `payments` |
| `<x>_states` | **uniquement les intentions** : quelle étape est demandée, par qui, quand | `ai_job_states` |
| `<x>_completed_steps` | **uniquement les étapes terminées**, confirmées ou rejetées | `ai_job_completed_steps` |

```sql
CREATE TABLE payment_states (                 -- 6 colonnes
  id uuid PRIMARY KEY, user_id uuid NOT NULL, payment_id uuid NOT NULL,
  step text NOT NULL, requested_by uuid, requested_at timestamptz NOT NULL,
  UNIQUE (user_id, id),
  FOREIGN KEY (user_id, payment_id) REFERENCES payments (user_id, id)
);
CREATE TABLE payment_completed_steps (        -- 7 colonnes
  state_id uuid PRIMARY KEY, user_id uuid NOT NULL, payment_id uuid NOT NULL,
  step text NOT NULL, outcome text NOT NULL CHECK (outcome IN ('confirmed', 'rejected')),
  completed_by text NOT NULL, completed_at timestamptz NOT NULL,       -- 'provider:campay', 'system'
  FOREIGN KEY (user_id, state_id) REFERENCES payment_states (user_id, id),
  FOREIGN KEY (user_id, payment_id) REFERENCES payments (user_id, id)
);
```

- **Les deux tables ne font que grandir** : `INSERT` seulement, jamais `UPDATE` ni `DELETE`. L'historique est gratuit.
- `state_id` est la **clé primaire** des étapes terminées : une intention se termine **une seule fois**. Un webhook Mobile Money rejoué est refusé par la base (23505, donc `ConflictError` traité comme déjà fait).
- `step` porte le nom de l'étape visée, au passé : `requested`, `paid`, `failed`, `generated`, `refunded`.
- Les **informations propres à une étape** (référence du fournisseur, motif d'échec, tokens et coût IA) vont dans une table de détail 1-1 (`payment_confirmations` : state_id, user_id, provider, provider_ref UNIQUE, amount_minor, currency), seulement si l'étape en a.
- **Action immédiate** : l'intention et l'étape terminée s'écrivent dans la **même transaction**.
- **Action qui attend un tiers** (paiement, génération IA) : l'intention s'écrit tout de suite, l'étape terminée à la réponse du tiers ou du worker.

### Statut courant

Il se **déduit** : c'est la dernière étape `confirmed`. Une intention sans étape terminée est **en attente**. La lecture se fait en SQL pur (deux tables ou plus, skill `ef-query`) avec `LEFT JOIN LATERAL … ORDER BY completed_at DESC LIMIT 1`.

Si `query-perf` **mesure** qu'une liste filtrée par statut est trop lente, il propose une table de lecture `<x>_current_status`, écrite dans la même transaction. Jamais d'avance, toujours avec l'accord du user.

### Dans l'agrégat

- `Request(step)` enregistre l'intention ; `Complete(stateId)` et `Reject(stateId)` la terminent. Les transitions permises sont vérifiées **là**.
- Le repository recharge le statut courant et les intentions en attente, pas tout l'historique.
- Chaque intention et chaque étape terminée **incrémente la `version`** de la racine.

## Règle 3 : le grand livre des crédits

- `credit_entries` est **immuable** : id, user_id, kind (`purchase`, `bonus`, `reservation`, `debit`, `refund`, `expiry`), amount (signé), source_id (tâche IA, paiement ou parrainage selon `kind`), expires_at, created_at : 7 colonnes. Une correction est une nouvelle ligne.
- Le **solde** se calcule depuis le grand livre. Un solde en cache (`credit_balances` : user_id, available, version) est mis à jour dans la même transaction, avec `CHECK (available >= 0)` (R9) et le verrou optimiste.
- Les crédits offerts expirent à 90 jours, les crédits achetés jamais (R10) : la colonne `expires_at` est nullable.
- Une référence de paiement ne crédite qu'**une seule fois** (`UNIQUE` sur la référence du fournisseur).

## Règle 4 : toujours

- `user_id` sur **chaque** table qui appartient à un utilisateur, en tête des index. Clé étrangère **composée** `(user_id, x_id)` quand une table d'un utilisateur référence une autre table du même utilisateur, avec `UNIQUE (user_id, id)` sur la table visée.
- Un id `uuid` vient du front ou d'`IIdGenerator`, jamais de la base : `ValueGeneratedNever()`.
- Les montants sont des **entiers** (`bigint`, suffixe `_minor`) avec leur devise ISO 4217. Jamais `decimal` ni `float` pour de l'argent stocké.
- Les dates sont en `timestamptz` (`DateTimeOffset` en C#), les noms en `snake_case` (convention EF) et les tables au pluriel.
- Une règle d'unicité métier = une contrainte `UNIQUE` (`HasIndex(...).IsUnique()`), pas seulement un contrôle dans le code.
- Le type SQL est explicite (`HasColumnType("text")`, `"jsonb"`, `"bigint"`, `"timestamptz"`).
- Suppression logique (`deleted_at`) seulement là où le PRD la prévoit (comptes, CV adaptés). Elle s'accompagne d'un index partiel `WHERE deleted_at IS NULL` et d'une purge à 30 jours.

## Contrôle automatique

`tests/CvIa.ArchitectureTests/DatabaseModelRules.cs` charge le modèle EF (`CvIaDbContext.Model`) et échoue :

- si une table a plus de 7 colonnes ;
- si une propriété s'appelle `Status` ou `State` ;
- si une clé primaire est générée par la base (`ValueGenerated != Never`) ;
- si une colonne d'argent n'est pas un `bigint`.

Une exception se demande au user, se note dans `docs/domains.md` et s'ajoute à la liste blanche du test.

## Checklist

- [ ] 7 colonnes ou moins, découpage par sujet ?
- [ ] Plusieurs statuts : `_states` + `_completed_steps`, sans colonne `status` ?
- [ ] Deux tables en `INSERT` seul, avec `state_id` en clé primaire des étapes terminées ?
- [ ] `user_id` partout, clés étrangères composées, index qui commencent par `user_id` ?
- [ ] Crédits : grand livre immuable, solde jamais négatif, référence de paiement unique ?
- [ ] `DatabaseModelRules` vert ?
