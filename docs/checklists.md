# Checklists

## UC-000 : socle backend (cas purement technique)

À faire dans l'ordre. Chaque case se coche avec une preuve : une commande lancée et sa sortie lue.

### Solution

- [x] `backend/global.json` (SDK 10.0.x, `rollForward: latestFeature`) et `backend/CvIa.slnx`
- [x] `Directory.Build.props` : `net10.0`, `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`, `AnalysisLevel` latest-recommended, `EnforceCodeStyleInBuild`, `GenerateDocumentationFile`
- [x] `Directory.Packages.props` (CPM), sans aucune version dans les `.csproj`
- [x] `.editorconfig` (conventions C#, sévérités des analyseurs)
- [x] Projets : `src/CvIa.Domain`, `src/CvIa.Application`, `src/CvIa.Infrastructure`, `src/CvIa.Api`, `tests/CvIa.UnitTests`, `tests/CvIa.IntegrationTests`, `tests/CvIa.ArchitectureTests`
- [x] Références de projet dans un seul sens : Api, puis Infrastructure, Application, Domain ; aucune référence de `Domain`
- [x] Le gabarit `weatherforecast` est supprimé
- [x] `backend/dotnet-tools.json` avec `dotnet-ef`

### Infrastructure locale

- [x] `backend/compose.yml` : `postgres:17` sur `127.0.0.1:5441`, `redis:7` sur `127.0.0.1:6390`, avec des volumes nommés
- [x] Chaîne de connexion `CvIa` entièrement dans `dotnet user-secrets` (rien dans `appsettings*.json`) ; mot de passe PostgreSQL local dans `backend/.env` (ignoré par git)
- [x] Port de l'API à 5180 dans `launchSettings.json`

### Socle `Shared`

- [x] `Domain/Shared` : `AggregateRoot`, `IDomainEvent`, `IIntegrationEvent`, `DomainError`, `NotFoundError`, `ConflictError`, `ConcurrencyConflictError`, `BusinessRuleViolation`
- [x] `Application/Shared` : `ICommand<T>`, `ICommandHandler<,>`, `ICommandDispatcher`, `IQuery<T>`, `IQueryHandler<,>`, `IQueryDispatcher`, `IIdGenerator`, `ICurrentUser`
- [x] `Infrastructure/Shared` : `CvIaDbContext` (Npgsql, `UseSnakeCaseNamingConvention`, `EnableRetryOnFailure`), `TransactionalCommandDispatcher`, `GuidV7IdGenerator`, `TimeProvider.System`, `DependencyInjection.AddInfrastructure`
- [x] Première migration (`Init`) relue
- [x] `Api` : `Program.cs` conforme au skill `aspnet-stack` (validation, JSON strict, ProblemDetails, `DomainExceptionHandler` dans `Shared/Middleware`, OpenAPI en Development seulement, politique de repli authentifiée, CORS en liste blanche, health checks), groupe `/api/v1`, `public partial class Program`
- [x] Serilog en JSON avec masquage des données personnelles
- [x] `CvIa.Api.http` avec `GET /health`

### Tests

- [x] xUnit v3 dans les trois projets de test ; `Microsoft.Extensions.TimeProvider.Testing`
- [x] `CvIa.ArchitectureTests` : `DomainIsPure`, `ApplicationHasNoInfrastructure`, `DatabaseModelRules` (7 colonnes, pas de `Status`, clés non générées). `NoForeignModuleInfrastructure` : **reporté** au deuxième module (aucun module aujourd'hui, la règle ne prouverait rien)
- [x] `CvIa.IntegrationTests` : fixture PostgreSQL Testcontainers, `CvIaApiFactory : WebApplicationFactory<Program>`, test `Migrations_cover_the_model` (`HasPendingModelChanges()` faux), test E2E `GET /health` répond 200, une route inconnue sans jeton répond 401, une erreur rend des ProblemDetails
- [x] `CvIa.UnitTests` : tests d'`AggregateRoot` (le `DomainExceptionHandler` est testé en intégration, il vit dans `Api`)

### Preuves

- [x] `dotnet build backend/CvIa.slnx` : 0 erreur, 0 avertissement
- [x] `cd backend && dotnet test --solution CvIa.slnx` : nombre de tests lu, tous verts (Docker démarré)
- [x] `dotnet format backend/CvIa.slnx --verify-no-changes`
- [x] `docs/migrations-history.md` mis à jour

## Nouveau module backend

- [ ] Le module est découpé en cas d'usage dans `docs/backlog.md` (`usecase-writer`)
- [ ] Les dossiers `<Module>` sont créés dans chaque couche **au premier cas d'usage**, pas avant
- [ ] `Add<Module>Handlers()` est enregistré dans `DependencyInjection`, et `Map<Module>()` dans `Program.cs`
- [ ] Le module est inscrit dans `docs/domains.md`, ses termes dans `docs/glossaire.md`
- [ ] Les données de démo sont dans le seed

## Compte admin de démo (Development)

1. Se connecter dans l'application avec un numéro de démo (code reçu dans Mailpit, http://localhost:8026). Un compte Google de démo n'a pas de numéro : il est refusé.
2. Reprendre le `id` de `GET /api/v1/me`, puis depuis `backend/` : `dotnet run --project src/CvIa.Api -- admin grant-role --user <uuid>`. La sortie finit par `granted` ou `already_admin`. Préférer `--user` à `--phone` : le numéro ne reste pas dans l'historique du shell.
3. `GET /api/v1/me` rend `isAdmin: true` à la requête suivante, sans se reconnecter. Retrait : `admin revoke-role --user <uuid>`.

## Socle frontend (même architecture que social-commerce)

- [x] Vite 8 + React 19 + TypeScript strict, alias `@/`, PWA (`vite-plugin-pwa`, icônes générées par `npm run pwa:assets`)
- [x] Store : Redux Toolkit + RTK Query (`gatewayQuery`), thunks `createAppAsyncThunk` + `apiMiddleware`, `redux-persist` (liste blanche vide)
- [x] Gateways injectés par `extraArgument` ; règle ESLint contre l'import direct d'un `Http*Gateway`
- [x] `HttpProvider` : URL de `VITE_API_BASE_URL`, en-tête `Idempotency-Key`, erreurs ProblemDetails converties en `ErrorState`
- [x] i18n react-intl FR/EN à clés typées ; thème clair, sombre ou système sans flash
- [x] Espace candidat : layout mobile (360 px), onglets du bas, routes paresseuses, placeholders par module
- [x] AppShell (`components/app-shell`) : barre latérale sur ordinateur, onglets du bas sur mobile, page active par préfixe, `AppShellActionBar`
- [x] Module modèle `system/status` (lecture `/health`, loader, écran, tests sur fake)
- [ ] Types de l'API générés (`npm run api:types`) : au premier endpoint `/api/v1`
- [ ] Jeton d'accès dans `HttpProvider` et redirection sur `unauthorized` : avec le module Identity
- [ ] React Compiler, React Hook Form, Testing Library : au premier besoin

## Nouveau module frontend

1. `models/`, `types/` : entités du module ; `*ApiDto` = alias des types de `shared/api/openapi.d.ts`.
2. Ports `gateway/read|write/<Module>ReadGateway.ts`, puis `infra/repo/read|write/Http<Module>*Gateway.ts`, `api-routes/`, `factory/<Module>Factory.ts`.
3. Déclarer les gateways dans `modules/<espace>/config/<Espace>Dependencies.ts` et `<Espace>ExtraArguments.ts`, puis dans `app/config/`.
4. Lectures : `infra/api/<module>Api.ts` (`api.injectEndpoints`, nouveaux tags dans `tagTypes`), loader de route.
5. Écritures : `usecases/<cas>/<Cas>Command.ts`, `<Cas>Response.ts`, `<Cas>Async.ts` ; id généré à l'ouverture du formulaire (`generateUuid`, sauf exceptions de CLAUDE.md) ; `Idempotency-Key` si l'action débite des crédits ou crée un paiement.
6. Écrans `infra/ui/` : regroupement mobile (accordéon, onglets, liste groupée), illustration dédiée pour l'action ou l'état vide, chargement, erreur (`QueryError`), état vide qui dit quoi faire, coût en crédits sur chaque bouton payant, textes dans `lib/i18n/lang/<module>/` (FR et EN).
7. Routes paresseuses dans le router de l'espace ; onglet ou lien de navigation.
8. Tests `tests/unit/` sur fakes ; `npm test`, puis `npm run check` avant le commit final.
