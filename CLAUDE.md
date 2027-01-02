# CLAUDE.md

Ce fichier contient les règles communes du projet pour Claude Code : orchestration des agents, mode de travail, stack, commandes, frontend et environnement. L'architecture backend est dans `backend/CLAUDE.md` : **lis-la avant toute tâche backend**. Tous les chemins sont relatifs à la racine du dépôt.

**Projet** : `dotnetProjetcv`, le module **CV IA**. Une PWA mobile first crée un **CV global**, puis génère à partir de lui un **CV adapté** à chaque offre d'emploi (lien, capture ou texte), avec une lettre de motivation en option. Le paiement se fait à l'usage, en **crédits** rechargés par Mobile Money ou par carte, en Afrique francophone et anglophone (FR et EN). La vague 1 vise le Cameroun.

**Documentation détaillée** (à charger selon la tâche) :

- `docs/cahier-des-charges/` : PRD et cahier des charges, source de `usecase-writer`. Ce dossier ne se modifie jamais.
- `docs/backlog.md` : cas d'usage à faire, dans l'ordre, et celui en cours.
- `docs/mise-en-service.md` : services à brancher, clés de configuration et réglages de production.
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

- **Skills du projet** (règles à charger avant d'écrire du code) : `backend-workflow` (le processus), `ddd`, `hexagonal`, `aspnet-stack`, `table-design`, `ef-query`, `tdd`, `security`, `clean-code`, `refactoring` ; côté front : `frontend-stack` (les règles du code front), `frontend-feature-hooks`, `frontend-components`, et les génériques `solid-principles`, `design-patterns`, `refactoring-guru` (adaptés de vossou ; `frontend-stack` prime sur leurs exemples).
- **Agents**, dans l'ordre où ils interviennent :

  | Agent | Rôle | Écrit du code | Modèle |
  |---|---|---|---|
  | `usecase-writer` | écrit le cas d'usage métier d'après le cahier des charges et découpe les modules | non, la partie métier de la fiche | opus |
  | `backend-architecture` | conçoit le cas d'usage : agrégat, tables, routes, contrat, événements | non, la partie technique de la fiche | opus |
  | `backend-builder` | écrit le cas d'usage en TDD : commande, agrégat, repository, migration, endpoint | oui | sonnet |
  | `query-perf` | écrit les lectures et vérifie les index et l'`EXPLAIN` | oui | sonnet |
  | `backend-reviewer` | cherche les bugs et les écarts aux règles | non | opus |
  | `backend-security` | cherche les failles exploitables | non | opus |
  | `frontend-architecture` | conçoit la partie front d'un cas d'usage (écrans, hooks, lectures, écritures, i18n, tests) ou audite un module | non, la section Front de la fiche ou un plan | opus |
  | `frontend-builder` | écrit le front en TDD, ou applique un pas de refactoring planifié | oui | sonnet |

- **Frontend** : `frontend-architecture` puis `frontend-builder`, adaptés des agents `frontend-architect` et `front-builder` de vossou, sur l'architecture de la section « Frontend » plus bas (celle de social-commerce, complétée des hooks de fonctionnalité et des invalidations déclarées). Ils passent quand le contrat d'API est figé.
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
| IA | port `ICvAssistant` sur **Microsoft.Extensions.AI** (`IChatClient`) | **Gemini** par le SDK officiel `Google.GenAI` (2026-12-22, offre gratuite en développement) ; branché seulement si `Ai:Gemini:ApiKey` est réglée (user-secrets) |
| Fichiers | PdfPig (PDF), Open XML SDK (Word), IA vision (images) ; stockage compatible S3 | URL signées à durée courte |
| PDF | **QuestPDF** (PDF et aperçu PNG), Word par Open XML SDK | choisi le 2026-12-22 (UC-042) ; licence Community à revoir avant la production |
| Tests | **xUnit v3**, Testcontainers (PostgreSQL), `WebApplicationFactory`, `FakeTimeProvider`, ArchUnitNET | **pas de Moq ni de NSubstitute** : fakes écrits à la main |
| Observabilité | Serilog (JSON, masquage des données personnelles), OpenTelemetry, Sentry, health checks | coût IA enregistré par action |
| Paquets | **Central Package Management** (`Directory.Packages.props`) | aucune version dans un `.csproj` |
| Frontend | **React 19 + Vite 8 + TypeScript 6 strict**, PWA (`vite-plugin-pwa`) | même architecture que social-commerce : voir « Frontend » |
| État front | **Redux Toolkit 2** (écritures : thunks) + **RTK Query** (lectures) | gateways injectés par `extraArgument` ; `redux-persist` + localForage pour les brouillons |
| UI | Tailwind CSS v4 + shadcn/ui sur **Base UI** (`@base-ui/react`) + lucide-react | tailles tactiles : 44 px minimum |
| i18n | **react-intl**, clés typées (`lib/i18n/lang`) | l'anglais doit avoir toutes les clés du français, sinon il ne compile pas |
| Tests front | **Vitest**, fakes écrits à la main | pas de `vi.mock` de module |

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

Frontend (npm, depuis `frontend/` ; Node ≥ 22.18) :

```bash
cd frontend
cp .env.example .env                # une fois
npm install
npm run dev                         # http://localhost:5173
npm test                            # Vitest
npm run check                       # lint, tests, build : avant le commit final
npm run api:types                   # régénère src/shared/api/openapi.d.ts depuis l'API lancée (/openapi/v1.json)
npm run pwa:assets                  # régénère les icônes PWA depuis public/favicon.svg
```

Ports locaux : API `5180`, Vite `5173`, PostgreSQL `5441`, Redis `6390`. Les ports 5000, 7000, 5432 et 5440 sont déjà pris sur le poste.

---

## Frontend (`frontend/`)

SPA Vite installable (PWA), **mobile first** : elle est conçue pour un écran de 360 px et un Android d'entrée de gamme (PRD §7).

- **Stack** : React 19, Vite 8, TypeScript strict, Tailwind CSS v4, shadcn/ui (Base UI), Redux Toolkit + RTK Query, React Router (routes paresseuses par page), React Hook Form + Zod (au premier formulaire), react-intl (`fr`, `en`), `vite-plugin-pwa`. Même architecture que `~/Projets/social-commerce/frontend`.
- **Budget** : premier chargement inférieur à 300 Ko compressés, images en WebP, code découpé par page, premier affichage utile en moins de 3 s en 3G.
- **Réseau instable** : brouillons sauvegardés en local, renvoi automatique, en-tête `Idempotency-Key` sur toute requête qui débite des crédits ou crée un paiement.
- **Contrat** : types générés depuis l'OpenAPI de l'API (`npm run api:types` écrit `src/shared/api/openapi.d.ts`), jamais réécrits à la main. Les `*ApiDto` d'un module sont des alias de ces types.
- **Le front génère l'id (UUID v7) de ce qu'il crée** et l'affiche tout de suite. Exception, l'id est généré par le backend pour : compte, session, OTP, paiement, mouvement de crédits, tâche IA.
- **Principes d'interface** (PRD §11) : une action principale par écran, gros boutons en bas d'écran, zones tactiles de 44 px minimum, états de chargement et d'erreur sur chaque écran, **coût en crédits affiché sur chaque bouton payant avant le clic**, toujours par `CreditPrice` (ou `useCreditPrice` dans une phrase), qui dit ce qui est offert ; solde trop court : `TopUpAction` (demande du user, 2026-12-28). Les refus disent pourquoi et quoi faire ensuite. Aucun texte en dur : tout passe par react-intl (FR et EN).
- **Accessibilité** : contrastes WCAG AA, textes agrandissables.
- **Allure d'application mobile** : les informations secondaires se replient (accordéon `components/ui/accordion`), les choix se présentent en onglets segmentés (`tabs`), les réglages en listes groupées (`list-group`). L'action principale de l'espace est le bouton central des onglets du bas (« + Nouvelle offre », PRD §11). Un état n'est affiché que s'il demande quelque chose à l'utilisateur (ex. le service ne répond pas).
- **Style « grille »** (validé le 2026-12-23, candidat et admin) : marges d'écran, écarts et intérieur des cartes de **12 px** sur mobile, 16 px sur ordinateur. Carte = utilitaire `surface` (jamais `rounded-* border bg-card` à la main). Accès rapides en tuiles (`TileGrid`, `Tile`, icône de couleur `tone`), états courts en `Pill`, boutons en pilule. Couleurs par les jetons `--header*` et `--tile-*` de `index.css`, clair et sombre.
- **Illustrations et icônes** : une action ou un état vide qui doit être compris d'un coup d'œil a son illustration SVG dessinée pour lui (`components/illustrations/`, 160 × 120, couleurs du thème, style plat). Ailleurs, une icône lucide-react en `size-5` (ligne de liste, onglet `size-6`). Ni pastille de couleur, ni étincelles, ni effet de flou.

### Architecture (`frontend/src`)

```
app/
  config/        env.ts, dependencies.ts (types des gateways), extra-argument.ts (injection)
  providers/     ThemeProvider, LanguageProvider
  router/        appRouter.tsx : espaces (candidat, puis admin)
  store/         create-store, root-reducer, api (RTK Query + gatewayQuery), create-app-thunk, hooks, listener
infrastructure/http/   HttpProvider (base des gateways, Idempotency-Key), interceptHttpException (ProblemDetails)
lib/i18n/              config, hooks (useI18n), lang/<module>/<module>-fr.ts et -en.ts
lib/theme/
shared/                errors/ (ErrorState), exceptions/, utils/generateUuid.ts, lib/utils.ts (cn), test-utils/ (createTestStore),
                       api/openapi.d.ts (généré)
components/ui/         shadcn/ui (Base UI) : formulaires (input, input-group, field, select, choice-group,
                       input-otp, textarea, checkbox, radio-group, switch, slider), alert, progress,
                       QueryError, accordion, tabs, list-group, pagination, scroll-area
components/feedback/   Busy (relecture), ActionError (action ratée, « Réessayer »), Loaders (PageLoader, BlockLoader, TaskLoader, PaperLoader, AppLoader), RouteLoader
components/mascot/     Mascot, MascotFace : la mascotte « le polo » (SVG et CSS) ; public/mascot.svg en est généré
components/illustrations/  illustrations SVG, une par action (créer un CV, importer, coller un lien…)
components/focus-shell/  FocusShell, FocusScreen, FocusActions : layout d'un parcours à finir (premier CV), sans barre latérale ni onglets
components/app-shell/  AppShell : layout de base de tout espace « tableau de bord » (un bloc par fichier)
modules/<espace>/                         candidate (layout mobile, onglets du bas, routes), system
modules/<espace>/<module>/
  models/  types/                         entités et types du module
  gateway/read/  gateway/write/           ports : <Module>ReadGateway.ts, <Module>WriteGateway.ts
  usecases/<cas>/                         <Cas>Command.ts + <Cas>Response.ts ; + <Cas>Async.ts (thunk) pour une écriture
  slices/                                 état client seulement (critères, sélection, brouillons)
  infra/
    api/                                  <module>Api.ts : lectures RTK Query (api.injectEndpoints + gatewayQuery) ;
                                          <module>CacheInvalidations.ts : invalidateWhen(thunk, tags)
    loaders/                              préchargement de route (util.prefetch)
    repo/read/  repo/write/               Http<Module>ReadGateway.ts, Http<Module>WriteGateway.ts
    repo/api-routes/  repo/factory/       URL de l'API ; <Module>Factory.ts : toutes les conversions du module
    storage/                              petites préférences en localStorage (jamais de jeton)
    validators/                           <Module>FormSchema.ts (Zod)
    ui/<feature>/                         <Feature>View.tsx + use<Feature>.ts (+ components/)
  tests/unit/
modules/<espace>/config/                  <Espace>Dependencies.ts, <Espace>ExtraArguments.ts
```

- **Lectures : RTK Query uniquement**, jamais un thunk ni un slice qui recopie des données serveur. `queryFn: gatewayQuery((deps, arg, signal) => …)` appelle le gateway injecté. Le loader de route précharge, l'écran lit avec le hook. Modèle : `modules/system/status`.
- **Écritures** : thunks `createAppAsyncThunk` + `apiMiddleware`. Ce qu'une commande change s'invalide dans `infra/api/<module>CacheInvalidations.ts` (`invalidateWhen(thunk, tags)`, enregistré dans `app/store/cache-invalidations.ts`), jamais par un `refetch()` dans l'écran. Tout nouveau tag se déclare dans `tagTypes` (`app/store/api.ts`). Modèle d'écriture avec affichage immédiat : `CreateProductAsync` de social-commerce.
- **`<Module>Factory` est le seul endroit des conversions** : `toFormValues(entity?)` (sans entité : nouvel id), `toCreateCommand(values)`, `fromCreateCommand(command)` (entité provisoire mise dans le cache RTK Query), `fromApi(dto)`.
- **Jamais d'import d'un `Http*Gateway`** hors de `modules/**/config/*ExtraArgument*.ts` : la règle ESLint `no-restricted-imports` le bloque.
- **Erreurs** : l'API renvoie des ProblemDetails ; `getErrorState` les range en `ErrorState { kind, status, code, fieldErrors }`. L'écran affiche `errors.<kind>` (ou une traduction du `code` métier), jamais le message brut de l'API.
- **Parcours à finir** (bienvenue, création du premier CV, import, attente de lecture) : `FirstCvScreen` sur `components/focus-shell`, routes `firstCvRoutes`, **jamais dans `AppShell`** (demande du user, 2026-12-24). En-tête bleu avec les étapes, croix vers l'accueil (absente tant que l'identité manque : menu langue et déconnexion à la place), actions dans `FocusActions`.
- **Layout des espaces** : `<AppShell config={…} />` (`components/app-shell`). Mobile : en-tête + contenu + onglets du bas (`tab: true`, 5 au plus ; le reste va dans l'onglet « Menu », qui ouvre la barre latérale en tiroir ; `mobileMenu: false` le retire quand tout tient dans les onglets ; `tabTitleId` donne un nom court à un onglet). Ordinateur : barre latérale réductible + en-tête. L'action principale d'un écran va dans `<AppShellActionBar>`, qui remplace les onglets du bas sur mobile (sa section parente prend `flex-1`). Le titre de la page est dans l'en-tête (fil d'Ariane de la route, ou `<AppShellHeaderTitle>`) : l'écran ne le répète pas et commence ses titres à `h2`. `<AppShellHeaderAction>` ajoute un bouton à l'en-tête, `<AppShellHero>` prolonge le bleu sous la première carte (parent en `gap-3`). Un nouvel espace (admin) = une nouvelle config, pas un nouveau layout.
- **Retour** (demande du user, 2026-12-28) : toute page du tableau de bord sauf l'accueil en a un, en haut ; il mène au parent du fil d'Ariane, sinon à l'accueil (`headerBack`, `components/app-shell/navigation.ts`). Sur téléphone, les onglets ordinaires n'en ont pas.
- **Annonces de succès** (même demande) : une écriture réussie se dit par un toast, déclaré dans `infra/api/<module>Successes.ts` (`announceWhen`, enregistré dans `app/store/success-announcements.ts`), textes dans `lib/i18n/lang/success` ; jamais un message « Enregistré » en double dans l'écran. Rien pour un enregistrement automatique, une tâche IA, un paiement ou un code envoyé.
- **Formulaires** : toujours les composants de `components/ui` (`Field` + `FieldLabel` + `FieldError`, `Input`, `InputGroup` pour un préfixe comme l'indicatif, `SelectOptions` pour une liste, `ChoiceGroup` / `MultiChoiceGroup` pour des choix en pilules, `Slider`, `InputOTP` pour un code). Champs de 48 px, texte à 16 px (pas de zoom sur iPhone), jamais de `<input>` stylé à la main dans un écran.
- **Base UI d'abord** (demande du user, 2026-12-30) : un composant interactif de `components/ui` se construit sur la primitive de `@base-ui/react`, jamais à la main ni avec un `<select>` du navigateur. Restent natifs, faute d'équivalent : choix d'un fichier, choix d'une couleur, tableau, calendrier. `FieldLabel`, `FieldDescription` et `FieldError` plantent hors d'un `Field` : hors champ, `FieldHint`.
- **Réessayer** (même demande) : une action ratée s'affiche par `ActionError` (`components/feedback`), avec `onRetry` si `canRetry(error)` (`shared/errors`) : réseau, panne, trop de demandes. Un refus (solde, valeur, droit) dit quoi faire, sans bouton. La relance reprend ce qui est à l'écran, avec le même id et la même `Idempotency-Key` tant que la demande n'a pas abouti. Une tâche IA échouée se redemande par `PaidRetry` (module `cvs`), prix affiché.
- **Longues listes** : toute liste qui grandit a ses pages (demande du user, 2027-01-01), page et taille dans l'adresse. Liste déjà chargée : `useListPages` ; liste découpée par l'API : `usePaging` (`shared/hooks/usePaging`) ; affichage par `ListGroup pagination` ou `Paged`. Un `name` par liste quand l'écran en a plusieurs. **CV sur ordinateur** : `StickyPaper` (module `documents`), la feuille reste à l'écran et défile dans son cadre.
- **Écrans** : chaque écran ou bloc interactif = une vue sans logique (`<Feature>View.tsx`) + un hook `use<Feature>.ts` qui exporte `type <Feature>Behavior = ReturnType<typeof use<Feature>>` (skill `frontend-feature-hooks`). Toute règle métier est une fonction pure de `models/`, testée. Quatre états toujours traités : 1er chargement par la mascotte (`PageLoader`, `BlockLoader`…), relecture `Busy`, erreur `QueryError` (avec « Réessayer »), vide `Empty` (avec l'action suivante).
- **Chargements** (demande du user, 2026-12-24) : toute attente montre la mascotte **et** dit l'action en mots simples (« On prépare le PDF »), jamais « Chargement », jamais un `Skeleton` ni un `Spinner`. Écran : `PageLoader` ; partie d'écran : `BlockLoader` ; tâche IA : `TaskLoader` ; aperçu de CV : `PaperLoader` ; bouton, tuile ou ligne de liste : la prop `pendingLabel`. Textes dans `lib/i18n/lang/loading`. Après un changement du dessin, régénérer `public/mascot.svg` : `npx vitest run src/components/mascot -u`.
- **Listes de choix** (demande du user, 2026-12-24) : un champ libre reste toujours sous les choix, avec un libellé qui dit quoi écrire (« Votre métier n'est pas là ? Écrivez-le ici »).
- **Tests** : fakes écrits à la main injectés par `createTestStore` (`shared/test-utils`), jamais de `vi.mock` ; on teste un comportement (lecture, thunk, règle pure, hook).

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
- **Aucun texte affiché codé en dur** : react-intl côté front, `.resx` côté back pour les SMS et les e-mails.
