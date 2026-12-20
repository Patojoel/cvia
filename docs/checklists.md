# Checklists

## UC-000 : socle backend (cas purement technique)

À faire dans l'ordre. Chaque case se coche avec une preuve : une commande lancée et sa sortie lue.

### Solution

- [x] `backend/global.json` (SDK 10.0.x, `rollForward: latestFeature`) et `backend/CvIa.slnx`
- [x] `Directory.Build.props` : `net10.0`, `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`, `AnalysisLevel` latest-recommended, `EnforceCodeStyleInBuild`, `GenerateDocumentationFile`
- [x] `Directory.Packages.props` (CPM), sans aucune version dans les `.csproj`
- [x] `.editorconfig` (conventions C#, sévérités des analyseurs)
- [x] Projets : `src/CvIa.Domain`, `src/CvIa.Application`, `src/CvIa.Infrastructure`, `src/CvIa.Api`, `tests/CvIa.UnitTests`, `tests/CvIa.IntegrationTests`, `tests/CvIa.ArchitectureTests`
- [x] Références de projet dans le sens Api → Infrastructure → Application → Domain ; aucune référence de `Domain`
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
- [x] `CvIa.IntegrationTests` : fixture PostgreSQL Testcontainers, `CvIaApiFactory : WebApplicationFactory<Program>`, test `Migrations_cover_the_model` (`HasPendingModelChanges()` faux), test E2E `GET /health` → 200, route inconnue sans jeton → 401, erreur → ProblemDetails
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
