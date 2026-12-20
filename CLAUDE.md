# CLAUDE.md

Ce fichier contient les règles communes du projet pour Claude Code : orchestration des agents, mode de travail, stack, commandes, frontend et environnement. L'architecture backend est dans `backend/CLAUDE.md` : **lis-la avant toute tâche backend**. Tous les chemins sont relatifs à la racine du dépôt.

**Projet** : `dotnetProjetcv`, le module **CV IA**. Une PWA mobile first crée un **CV global**, puis génère à partir de lui un **CV adapté** à chaque offre d'emploi (lien, capture ou texte), avec une lettre de motivation en option. Le paiement se fait à l'usage, en **crédits** rechargés par Mobile Money ou par carte, en Afrique francophone et anglophone (FR et EN). La vague 1 vise le Cameroun.

**Documentation détaillée** (à charger selon la tâche) :

- `docs/cahier-des-charges/` : PRD et cahier des charges, source de `usecase-writer`. Ce dossier ne se modifie jamais.
- `docs/backlog.md` : cas d'usage à faire, dans l'ordre, et celui en cours.
- `docs/use-cases/` : une fiche par cas d'usage (partie métier, puis partie technique), validée avant le code.
- `docs/domains.md` : modules backend, commandes et queries existantes, exceptions aux règles.
- `docs/glossaire.md` : termes métier et leur nom dans le code.
- `docs/events.md` : événements et leurs abonnés.
- `docs/migrations-history.md` : historique des migrations EF Core.
- `docs/checklists.md` : checklists pas à pas (socle, nouveau module).

**Config Claude Code** (`.claude/`) :

- **Skills officiels .NET** (marketplace `dotnet-agent-skills` = dépôt [`dotnet/skills`](https://github.com/dotnet/skills) de l'équipe .NET de Microsoft). Ils sont déclarés dans `.claude/settings.json` et Claude Code propose de les installer à l'ouverture du projet. Sinon, tape `/plugin marketplace add dotnet/skills`, puis `/plugin install <plugin>@dotnet-agent-skills`, redémarre et vérifie avec `/skills`. Les plugins actifs sont `dotnet`, `dotnet-aspnetcore`, `dotnet-data`, `dotnet-test`, `dotnet-nuget` et `dotnet-ai`.

  | Skill officiel | Quand le charger |
  |---|---|
  | `dotnet-aspnetcore:dotnet-webapi` | endpoint Minimal API, OpenAPI, ProblemDetails, fichier `.http` |
  | `dotnet-data:optimizing-ef-core-queries` | toute lecture ou écriture EF Core à relire ou optimiser |
  | `dotnet-test:test-authoring` | écrire ou réparer des tests, câbler un projet de test |
  | `dotnet-test:test-review` | relire la qualité des tests (lecture seule) |
  | `dotnet-test:dotnet-testability` | remplacer `DateTime.UtcNow`, `Guid.NewGuid()`, `HttpClient`… par une couture testable |
  | `dotnet-test:dotnet-test-runner` | filtre de test non évident, zéro test exécuté, couverture |
  | `dotnet:csharp-refactoring` | refactoring C# sans changement de comportement |
  | `dotnet:csharp-expert` | aiguillage vers le bon skill .NET, ou question de langage C# |
  | `dotnet:msbuild` | erreur de build, `Directory.Build.props` |
  | `dotnet-nuget:convert-to-cpm` | versions de paquets (`Directory.Packages.props`) |
  | `dotnet-ai:technology-selection` | choix des briques IA (Microsoft.Extensions.AI…) |

  **En cas de conflit, les règles du projet priment** sur les conseils génériques d'un skill officiel. Conflits connus : `test-authoring` propose des mocks, alors que le projet impose des fakes écrits à la main ; `dotnet-webapi` propose une « couche service par entité », alors que le projet impose un handler par cas d'usage.

- **Skills du projet** (règles à charger avant d'écrire du code) : `backend-workflow` (le processus), `ddd`, `hexagonal`, `aspnet-stack`, `table-design`, `ef-query`, `tdd`, `security`, `clean-code`, `refactoring`.
- **Agents**, dans l'ordre où ils interviennent :

  | Agent | Rôle | Écrit du code | Modèle |
  |---|---|---|---|
  | `usecase-writer` | écrit le cas d'usage métier d'après le cahier des charges et découpe les modules | non, la partie métier de la fiche | opus |
  | `backend-architecture` | conçoit le cas d'usage : agrégat, tables, routes, contrat, événements | non, la partie technique de la fiche | opus |
  | `backend-builder` | écrit le cas d'usage en TDD : commande, agrégat, repository, migration, endpoint | oui | sonnet |
  | `query-perf` | écrit les lectures et vérifie les index et l'`EXPLAIN` | oui | sonnet |
  | `backend-reviewer` | cherche les bugs et les écarts aux règles | non | opus |
  | `backend-security` | cherche les failles exploitables | non | opus |

- **Frontend** : pas encore d'agent ni de skill dédié. La session principale écrit le front en suivant la section « Frontend » plus bas.
- **Hooks** : aucun n'est installé. Rien ne bloque donc automatiquement un secret commité ou une migration modifiée : ces règles reposent sur la relecture.

---

## Orchestration : qui fait quoi

**Règle d'or : un seul cas d'usage en cours.** Il est conçu, écrit, relu, sécurisé et clôturé avant que le suivant commence. Toute demande backend suit le skill `backend-workflow`.

```
1 Cadrer ──► 2 Concevoir ──► 3 Écrire ─► 4 Lire ─► 5 Relire ─► 6 Sécuriser ─► 7 Clôturer
 usecase-     backend-        backend-    query-    backend-    backend-        docs, démo,
 writer       architecture    builder     perf      reviewer    security        commit proposé
   │               │             ▲                     │           │
   ▼               ▼             └──── constats ───────┴───────────┘
 accord du user  accord du user
```

- La session principale découpe, délègue, intègre et lance la suite complète. Elle ne délègue pas ce qui tient en quelques appels d'outils.
- Le back et le front d'une même fonctionnalité peuvent partir **en parallèle** dès que le contrat d'API est figé, c'est-à-dire le document OpenAPI généré par l'API. Les types TypeScript du front en sont générés : le contrat d'abord, puis les deux côtés.
- Les agents backend passent l'un après l'autre. Pour deux agents en parallèle (back et front), utilise des worktrees isolés (`isolation: "worktree"`). Chaque agent ne lance que les tests de ce qu'il a touché ; la session principale fusionne et lance la suite complète une seule fois.
- Chaque consigne donnée à un agent rappelle : le mode de la session, le périmètre exact (fichiers, module), les règles « tous modes » ci-dessous et le contenu attendu du rapport.
- Un rapport d'agent n'est pas une preuve : la session principale relit le diff et relance les tests avant d'annoncer un résultat.

---

## Mode de travail : à demander au user en début de session

**Avant toute tâche de code, la session principale demande au user le mode de la session.** Le mode vaut pour toute la session et se rappelle dans chaque consigne donnée à un agent.

| Mode | Revues | Tests | Code |
|---|---|---|---|
| **full** (strict) | Porte de revue complète : `backend-reviewer` systématique sur le back, le front relu par la session principale, `backend-security` dès que le périmètre critique est touché. | Tests des projets touchés pendant le travail, puis `dotnet test --solution CvIa.slnx` (depuis `backend/`) avant le commit final. | Standard |
| **light** | **Sécurité seulement**, et uniquement sur le périmètre critique. Pas de `backend-reviewer`. | On teste **le code écrit** (filtre sur le module). La suite complète ne tourne qu'une fois, avant le commit final. | Concis, priorité à l'avancement |

**Périmètre critique** : `backend-security` est obligatoire dans les deux modes sur ce qui touche :

- l'authentification : OTP par SMS ou WhatsApp, JWT et refresh token, Google OAuth ;
- l'autorisation : politiques, rôle admin, routes `AllowAnonymous` ;
- la **propriété des données** : chaque CV, offre, lettre ou paiement appartient à un `UserId` ;
- les crédits, les paiements, les webhooks des fournisseurs et le parrainage ;
- l'upload de fichiers (CV, photos, captures d'offres) ;
- la **lecture d'un lien d'offre** (risque de SSRF) ;
- les prompts et les sorties IA : injection de prompt, validation du schéma (R7), anti-invention (R5) ;
- les données personnelles : export, suppression du compte, logs ;
- les secrets et la configuration de prod ;
- le temps réel (hub SignalR).

**Inchangé dans tous les modes** :

- TDD, test rouge d'abord (skill `tdd`) ;
- les règles non négociables de `backend/CLAUDE.md` (tables, migrations, lectures, dispatcher transactionnel, domaine pur…) ;
- les tests des projets touchés verts avant commit ;
- le seed de démo des données affichées ;
- ne jamais annoncer un vert non obtenu.

---

## Stack (PRD §8)

| Couche | Choix | Notes |
|---|---|---|
| Runtime backend | **.NET 10 (LTS)**, C# 14, SDK fixé par `backend/global.json` | `Nullable` activé, avertissements traités en erreurs |
| API | **ASP.NET Core Minimal APIs**, OpenAPI intégré (`AddOpenApi`) | jamais Swashbuckle (skill `dotnet-webapi`) ; préfixe `/api/v1` |
| Architecture | **Monolithe modulaire, Clean Architecture** : projets `Domain`, `Application`, `Infrastructure`, `Api` | **handlers simples, sans MediatR** (licence commerciale depuis la v13) |
| Validation | validation intégrée de .NET 10 (`AddValidation()` + annotations) | FluentValidation seulement si une règle d'entrée ne s'exprime pas autrement |
| Persistance | **PostgreSQL 17** + **EF Core 10** (Npgsql), noms en `snake_case` | écriture par repository ; lecture LINQ sur une table, SQL pur dès deux tables |
| Tâches de fond | `BackgroundService` + file PostgreSQL, ou Hangfire | décision au premier cas d'usage IA |
| Temps réel | **SignalR** | progression des tâches IA |
| Cache et limites | Redis, `Microsoft.AspNetCore.RateLimiting` | OTP, IA, routes publiques |
| IA | port `IAiProvider` sur **Microsoft.Extensions.AI** (`IChatClient`) | fournisseur à choisir (question ouverte du PRD) |
| Fichiers | PdfPig (PDF), Open XML SDK (Word), IA vision (images) ; stockage compatible S3 | URL signées à durée courte |
| PDF | QuestPDF (vérifier la licence) ou HTML → PDF par Playwright | question ouverte du PRD |
| Tests | **xUnit v3**, Testcontainers (PostgreSQL), `WebApplicationFactory`, `FakeTimeProvider`, ArchUnitNET | **pas de Moq ni de NSubstitute** : fakes écrits à la main |
| Observabilité | Serilog (JSON, masquage des données personnelles), OpenTelemetry, Sentry, health checks | coût IA enregistré par action |
| Paquets | **Central Package Management** (`Directory.Packages.props`) | aucune version dans un `.csproj` |
| Frontend | **React 19 + Vite + TypeScript strict**, PWA (`vite-plugin-pwa`) | voir « Frontend » |

> Une API récente se vérifie sur learn.microsoft.com, pour la version installée, avant son premier usage. Un changement de brique (MediatR, Dapper, Hangfire…) met à jour ce tableau **et** les skills concernés dans le même commit.

---

## Commandes

> **Lance-les depuis `backend/`**, jamais depuis la racine : `backend/global.json` active le lanceur de tests Microsoft.Testing.Platform (xUnit v3) et fixe le SDK ; depuis la racine, `dotnet test` retombe sur VSTest et échoue (`MSB1001: Unknown switch`). `dotnet-ef` est un outil local déclaré dans `backend/dotnet-tools.json` (`dotnet tool restore`).

```bash
cd backend

# Infrastructure locale (en premier) : PostgreSQL 5441 + Redis 6390
docker compose up -d

dotnet build CvIa.slnx                              # zéro erreur, zéro avertissement
dotnet run --project src/CvIa.Api                   # API sur http://localhost:5180, OpenAPI sur /openapi/v1.json (Development)

# Tests (Microsoft.Testing.Platform : --project / --solution, filtres --filter-namespace / --filter-class / --filter-method)
dotnet test --project tests/CvIa.UnitTests --filter-namespace "*.<Module>*"          # unit, sans Docker
dotnet test --project tests/CvIa.ArchitectureTests                                     # couches, modules, règles des tables
dotnet test --project tests/CvIa.IntegrationTests --filter-namespace "*.<Module>*"   # intégration et E2E HTTP (Docker requis)
dotnet test --solution CvIa.slnx                                                       # tout, avant le commit final
dotnet format CvIa.slnx --verify-no-changes

# Base de données
dotnet ef migrations add <Nom> -p src/CvIa.Infrastructure -s src/CvIa.Api -o Shared/Persistence/Migrations
dotnet ef migrations script --idempotent -p src/CvIa.Infrastructure -s src/CvIa.Api   # SQL à relire
dotnet ef database update -p src/CvIa.Infrastructure -s src/CvIa.Api                  # base locale seulement

# Sécurité des dépendances
dotnet list CvIa.slnx package --vulnerable --include-transitive
```

Ports locaux : API `5180`, Vite `5173`, PostgreSQL `5441`, Redis `6390`. Les ports 5000, 7000, 5432 et 5440 sont déjà pris sur le poste.

---

## Frontend (`frontend/`)

SPA Vite installable (PWA), **mobile first** : elle est conçue pour un écran de 360 px et un Android d'entrée de gamme (PRD §7).

- **Stack** : React 19, Vite, TypeScript strict, Tailwind CSS, shadcn/ui (Radix), TanStack Query (lectures et cache), React Router (routes paresseuses par page), React Hook Form + Zod, i18next (`fr`, `en`), `vite-plugin-pwa`.
- **Budget** : premier chargement inférieur à 300 Ko compressés, images en WebP, code découpé par page, premier affichage utile en moins de 3 s en 3G.
- **Réseau instable** : brouillons sauvegardés en local, renvoi automatique, en-tête `Idempotency-Key` sur toute requête qui débite des crédits ou crée un paiement.
- **Contrat** : types générés depuis l'OpenAPI de l'API, jamais réécrits à la main.
- **Le front génère l'id (UUID v7) de ce qu'il crée** et l'affiche tout de suite. Exception, l'id est généré par le backend pour : compte, session, OTP, paiement, mouvement de crédits, tâche IA.
- **Principes d'interface** (PRD §11) : une action principale par écran, gros boutons en bas d'écran, zones tactiles de 44 px minimum, états de chargement et d'erreur sur chaque écran, **coût en crédits affiché sur chaque bouton payant avant le clic**. Les refus disent pourquoi et quoi faire ensuite. Aucun texte en dur : tout passe par i18next (FR et EN).
- **Accessibilité** : contrastes WCAG AA, textes agrandissables.

---

## Environnement

- **API** : `appsettings.json`, puis `appsettings.{Environment}.json`, puis les variables d'environnement. Les options sont validées au démarrage (`ValidateDataAnnotations().ValidateOnStart()`). Les secrets restent dans `dotnet user-secrets` en local et dans le coffre de l'hébergeur ailleurs, **jamais dans un `appsettings*.json` commité**.
- **Web** : `VITE_API_BASE_URL` (préfixe `/api/v1` compris). Toute variable `VITE_*` est publique : jamais de secret.
- Environnements : `Development`, `Test`, `Staging`, `Production` (`ASPNETCORE_ENVIRONMENT`).

---

## Points de vigilance

- **Tests obligatoires après tout changement**, en lisant le **nombre** de tests exécutés : « 0 test » est un faux vert.
- **Seed obligatoire** : toute donnée affichée a ses données de démo (pays, packs, modèles, utilisateur de démo).
- **Tout ce qui varie par pays** (langue, devise, prix des packs, moyens de paiement, conventions de CV) **est paramétré en base, jamais codé en dur** (PRD §6).
- **Aucun texte affiché codé en dur** : i18next côté front, `.resx` côté back pour les SMS et les e-mails.
