# CLAUDE.md : backend

Ce fichier décrit l'architecture et les règles du backend ASP.NET Core (.NET 10). Les règles communes (mode de travail, orchestration, stack, commandes) sont dans le `CLAUDE.md` racine et s'appliquent aussi ici. **Le processus de travail suit le skill `backend-workflow`**, un seul cas d'usage à la fois. Tous les chemins sont relatifs à la racine du dépôt.

---

## I. ARCHITECTURE

### I.1. Solution : Clean Architecture, découpée en modules

```
backend/
  CvIa.slnx  global.json  Directory.Build.props  Directory.Packages.props  .editorconfig  compose.yml
  src/
    CvIa.Domain/                       # aucune dépendance NuGet ni projet
      Shared/                          # AggregateRoot, IDomainEvent, IIntegrationEvent, erreurs de base, VO transverses (≥ 3 modules)
      <Module>/                        # agrégats, VO, événements, erreurs, ports d'écriture (I<X>Repository)
    CvIa.Application/                  # dépend de Domain
      Shared/                          # ICommand<TResponse>, ICommandHandler, ICommandDispatcher, IQuery<T>, IQueryHandler, IIdGenerator, ICurrentUser
      <Module>/
        Commands/<UseCase>/            # <UseCase>Command.cs, <UseCase>Response.cs, <UseCase>Handler.cs
        Queries/<UseCase>/             # <UseCase>Query.cs, <UseCase>ReadModel.cs, I<UseCase>Reader.cs (port), <UseCase>Handler.cs
        Subscribers/                   # When<Fait>.cs : délègue à un handler
        Ports/                         # ports vers l'extérieur : IAiProvider, IPaymentProvider, IJobOfferFetcher, IFileStorage…
    CvIa.Infrastructure/               # dépend d'Application et de Domain ; EF Core, Npgsql, SDK externes
      Shared/Persistence/              # CvIaDbContext, Migrations/, TransactionalCommandDispatcher, Outbox/
      <Module>/
        Persistence/                   # <X>Record.cs, <X>RecordConfiguration.cs, <X>RecordMapper.cs, Ef<X>Repository.cs
        Readers/                       # Ef<UseCase>Reader.cs (une table) ou Sql<UseCase>Reader.cs (deux tables ou plus)
        Providers/                     # adapters : CampayPaymentProvider, OpenAiChatProvider, AngleSharpJobOfferFetcher…
      DependencyInjection.cs           # AddInfrastructure(...) : le seul endroit qui lie un port à son adapter
    CvIa.Api/                          # dépend d'Application et d'Infrastructure (composition root)
      Program.cs
      Shared/                          # Middleware/DomainExceptionHandler.cs, CurrentUser, conventions d'endpoints
      <Module>/
        <Module>Endpoints.cs           # static Map<Module>(this IEndpointRouteBuilder)
        Requests/                      # <UseCase>Request.cs (sealed record, annotations de validation)
        Mappers/                       # <UseCase>Mapper.cs : convertit requête HTTP et utilisateur en Command ou Query
      CvIa.Api.http                    # un appel par endpoint (skill dotnet-webapi)
    CvIa.Worker/                       # créé au premier besoin : tâches IA, lecture des liens, PDF, relais d'outbox
  tests/
    CvIa.UnitTests/      <Module>/…  Fakes/  Builders/
    CvIa.IntegrationTests/  Persistence/  Http/  Infrastructure/ (PostgresFixture, CvIaApiFactory)
    CvIa.ArchitectureTests/   # couches, modules, règles des tables sur le modèle EF
```

**Modules** (PRD §8) : `Identity`, `Cv` (global, adaptés, versions, lettres), `JobOffers`, `Ai`, `Billing` (crédits, packs, paiements), `Documents` (PDF, modèles), `Referral`, `Admin`. Le nom du module est le même dans chaque couche (`CvIa.Domain.Billing`, `CvIa.Application.Billing`…).

**Règles de dépendance**, imposées par les références de projet **et** vérifiées par `CvIa.ArchitectureTests` :

- `Domain` ne référence rien : ni `Microsoft.*` (sauf `System.*`), ni EF Core, ni ASP.NET Core, ni attribut de persistance ou de sérialisation.
- `Application` référence `Domain` seulement. Elle n'utilise ni `Microsoft.EntityFrameworkCore`, ni `HttpContext`, ni SDK externe, ni SQL. `Microsoft.Extensions.DependencyInjection.Abstractions` et `Microsoft.Extensions.AI.Abstractions` restent permis.
- `Infrastructure` implémente les ports. Aucun type d'un SDK externe ne sort de `Infrastructure`.
- Un module n'utilise jamais les types d'`Infrastructure` ni d'`Api` d'un autre module. Pour **écrire** ailleurs, il passe par un événement ; pour **lire** ailleurs, par une query.

### I.2. CQRS

#### A. Commandes (écriture)

Un cas d'usage d'écriture tient dans **un dossier de trois fichiers**, plus un mapper côté API.

| Pièce | Fichier | Rôle |
|---|---|---|
| `<UseCase>Command` | `Application/<Module>/Commands/<UseCase>/` | données d'entrée, `sealed record` |
| `<UseCase>Response` | même dossier | résultat, `sealed record`, **construit par le handler** |
| `<UseCase>Handler` | même dossier | orchestre : charger, appeler l'agrégat, sauver, retourner la `Response` |
| `<UseCase>Mapper` | `Api/<Module>/Mappers/` | convertit la requête HTTP et `ICurrentUser` en `Command` |

```
HTTP ─► Endpoint ─► Mapper.ToCommand() ─► ICommandDispatcher (transaction) ─► Handler ─► Agrégat
                                                                    │  └─► port ◄── Ef<X>Repository
client ◄──────────── TypedResults ◄── Response ◄───────────────────┘
```

```csharp
// Application/Cv/Commands/RenameTailoredCv/RenameTailoredCvCommand.cs
public sealed record RenameTailoredCvCommand(Guid UserId, Guid TailoredCvId, string Title)
    : ICommand<RenameTailoredCvResponse>;

// Application/Cv/Commands/RenameTailoredCv/RenameTailoredCvResponse.cs
/// <summary>Résultat du renommage d'un CV adapté.</summary>
public sealed record RenameTailoredCvResponse(Guid TailoredCvId, bool IsRenamed);

// Application/Cv/Commands/RenameTailoredCv/RenameTailoredCvHandler.cs
public sealed class RenameTailoredCvHandler(ITailoredCvRepository tailoredCvs, TimeProvider clock)
    : ICommandHandler<RenameTailoredCvCommand, RenameTailoredCvResponse>
{
    public async Task<RenameTailoredCvResponse> Handle(RenameTailoredCvCommand command, CancellationToken ct)
    {
        var cv = await tailoredCvs.GetOfOwner(command.UserId, command.TailoredCvId, ct); // NotFoundError si absent ou à un autre
        cv.Rename(command.Title, clock.GetUtcNow());                                      // règle dans l'agrégat
        await tailoredCvs.Save(cv, ct);                                                   // persiste + événements
        return new RenameTailoredCvResponse(cv.Id, IsRenamed: true);
    }
}
```

- La **Command** contient uniquement des données : ni méthode, ni `HttpContext`, ni attribut de validation (la validation d'entrée est sur la `Request`).
- La **Response** est construite **uniquement par le handler**. Elle porte les identifiants utiles et `Is<Fait>` ; jamais un agrégat ni un `Record` EF. Une erreur ne se retourne pas : elle se lève (I.4).
- Le **handler** orchestre et ne porte **aucune règle métier**. Il n'ouvre aucune transaction à la main et ne contient aucun `try/catch` d'erreur système.
- `CancellationToken` est accepté et transmis partout (skill `dotnet-webapi`).

#### B. Queries (lecture)

```
Application/<Module>/Queries/<UseCase>/
  <UseCase>Query.cs        # sealed record : IQuery<<UseCase>ReadModel>
  <UseCase>ReadModel.cs    # sealed record, projection minimale
  I<UseCase>Reader.cs      # port de lecture
  <UseCase>Handler.cs      # appelle le port, retourne le read model
Infrastructure/<Module>/Readers/
  Ef<UseCase>Reader.cs  ou  Sql<UseCase>Reader.cs
```

**C'est le nombre de tables lues qui décide** (skill `ef-query`) :

| La query lit… | Implémentation |
|---|---|
| **une seule table** | **LINQ EF Core** : `AsNoTracking()`, `Where(UserId)`, `Select(...)` vers le read model |
| **deux tables ou plus** (jointure, sous-requête, statut courant) | **SQL pur paramétré** : `db.Database.SqlQuery<Row>($"...")`, interpolé donc paramétré |

`Include`, une navigation dans un `Select`, ou deux requêtes assemblées en C# **sont des jointures** : on écrit du SQL pur.

**Règles obligatoires des lectures :**

1. `user_id` (le propriétaire) est filtré dès l'entrée, dans chaque `WHERE`, chaque CTE et chaque jointure, sauf pour une donnée de référence publique (pays, packs, modèles). Les colonnes sont listées, jamais `SELECT *`, et une lecture ne passe jamais par un repository d'agrégat.
2. SQL **toujours** par `SqlQuery<T>($"…")` / `FromSql($"…")` / `ExecuteSql($"…")`. Les variantes `*Raw` sont **interdites** avec une valeur concaténée ou interpolée. Un tri dynamique passe par une liste blanche.
3. Un read model est un `sealed record`, jamais un `Record` EF ni un agrégat.
4. Une query se teste **en E2E uniquement**, et ce test s'écrit avant elle.
5. Un **rapport d'analyse** est obligatoire : index vérifiés sur la vraie base (`pg_indexes`, `EXPLAIN (ANALYZE, BUFFERS)`), jamais estimés.

#### C. `ICommandDispatcher` : la seule porte d'entrée des écritures

L'implémentation `TransactionalCommandDispatcher` (`Infrastructure/Shared/Persistence`) :

1. ouvre la transaction dans la stratégie d'exécution Npgsql (`db.Database.CreateExecutionStrategy().ExecuteAsync(...)`). Une commande imbriquée rejoint la transaction en cours ;
2. résout le handler et l'exécute ;
3. appelle `SaveChangesAsync` **une seule fois** : les repositories ajoutent au `DbContext`, ils ne sauvent pas eux-mêmes ;
4. pendant ce `SaveChanges`, les `IIntegrationEvent` des agrégats deviennent des lignes de l'`outbox`, dans la même transaction ;
5. valide la transaction, puis retourne la `Response` ;
6. journalise le nom de la commande, sa durée et son résultat, **jamais son contenu**, puis relance toujours l'erreur.

Toute écriture passe par lui : endpoint, webhook, tâche de fond, consommateur d'événement.

**Interdits** : un endpoint qui injecte un handler ou le `DbContext` ; une `Command` ou une `Response` construite dans un endpoint ; `BeginTransaction` ou `SaveChanges` dans un handler ou un repository ; un événement publié par le handler à la place de l'agrégat.

### I.3. Événements

- Un **`IDomainEvent`** est synchrone, dans la même transaction. Ses abonnés (`Application/<Module>/Subscribers/When<Fait>.cs`) reçoivent le handler cible et lui délèguent, sans logique.
- Un **`IIntegrationEvent`** part après validation par l'**outbox** et peut être livré plusieurs fois : son consommateur doit être **idempotent** (table `processed_events (consumer, event_id)` unique, écrite dans la transaction de l'effet).
- Un événement est un **fait métier au passé** (`TailoredCvGenerated`, `CreditsDebited`, `PaymentConfirmed`), jamais `*Created`, `*Updated` ni `*Saved`. Son `Type` (`billing.payment_confirmed`) est un contrat et ne se renomme pas.
- Chaque événement est documenté dans `docs/events.md`.

### I.4. Couche HTTP (Minimal APIs, skill `dotnet-webapi`)

```csharp
// Api/Cv/CvEndpoints.cs
public static class CvEndpoints
{
    public static IEndpointRouteBuilder MapCv(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/tailored-cvs").WithTags("TailoredCvs").RequireAuthorization();

        group.MapPatch("/{id:guid}/title", (Guid id, RenameTailoredCvRequest body, ICurrentUser user,
                ICommandDispatcher commands, CancellationToken ct) =>
                commands.Send(RenameTailoredCvMapper.ToCommand(id, body, user), ct))
            .WithName("RenameTailoredCv")
            .WithSummary("Renommer un CV adapté")
            .Produces<RenameTailoredCvResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return api;
    }
}
```

- `Program.cs` déclare `var api = app.MapGroup("/api/v1");`, puis `api.MapIdentity(); api.MapCv(); …`.
- **Un endpoint tient en une expression** : mapper, puis dispatcher, puis `TypedResults`. Il ne contient aucune logique et ne construit ni `Command` ni `Response`. Pour un `201`, il écrit `TypedResults.Created($"/api/v1/x/{r.Id}", r)`. Une tâche IA renvoie `202 Accepted` avec l'id de l'`AiJob` (PRD §10).
- Le **mapper** est une fonction statique pure : il renomme, convertit et assemble, sans I/O ni règle. `UserId` vient **toujours** d'`ICurrentUser` (claims du JWT), jamais du corps ni de la query.
- **Validation** : la `Request` est un `sealed record` avec `required` et des annotations (`[Required]`, `[MaxLength]`, `[Range]`) ; `builder.Services.AddValidation()` les applique. Une propriété inconnue est refusée (`UnmappedMemberHandling = Disallow`).
- **JSON strict** (projet neuf, skill `dotnet-webapi`) : `NumberHandling = Strict`, `PropertyNameCaseInsensitive = false`, `AllowDuplicateProperties = false`, `JsonStringEnumConverter`. Les dates sont en `DateTimeOffset`.
- **Idempotence** : toute route qui débite des crédits ou crée un paiement exige l'en-tête `Idempotency-Key` (PRD §10). La clé est unique en base par utilisateur et par route ; un rejeu renvoie la même `Response`.
- **OpenAPI** : `AddOpenApi()`, servi seulement hors production. Chaque endpoint a `WithName`, `WithSummary` et `Produces*`, et chaque `Request` ou `Response` a son `/// <summary>`.

**Convention d'erreur** : `DomainExceptionHandler : IExceptionHandler` (`Api/Shared/Middleware/`) produit des **ProblemDetails** (RFC 7807) avec une extension `code`.

| Cas | Levée par | HTTP |
|---|---|---|
| Entrée invalide | validation intégrée | 400 + `errors` par champ |
| Non authentifié, jeton expiré | authentification JWT | 401 |
| Droit insuffisant (rôle admin) | politique d'autorisation | 403 |
| Ressource absente **ou d'un autre utilisateur** | `NotFoundError` | 404 (ne révèle pas l'existence) |
| Conflit (unicité, version, clé d'idempotence) | `ConflictError` | 409 |
| Règle métier refusée (solde insuffisant…) | `BusinessRuleViolation` et ses sous-classes | 422 + `code` stable (`INSUFFICIENT_CREDITS`) |
| Trop de requêtes | limiteur de débit | 429 |
| Inattendu | tout le reste | 500, journalisé, aucun détail technique au client |

Les erreurs métier vivent dans `Domain/<Module>/Errors` et ne connaissent pas HTTP. Le `Detail` des ProblemDetails n'est jamais `exception.Message` pour une erreur inattendue.

Le message d'une `DomainError` part au client (`Detail`) et dans les logs : c'est un **texte constant**, sans donnée personnelle (téléphone, e-mail, nom) ni identifiant appartenant à un autre utilisateur. Le détail utile au front passe par le `code`.

### I.5. Socle partagé

| Emplacement | Contenu |
|---|---|
| `Domain/Shared` | `AggregateRoot` (`Record(event)`, `PullEvents()`, `IsNew`, `Version`), `IDomainEvent`, `IIntegrationEvent`, `DomainError` et ses sous-classes `NotFoundError`, `ConflictError`, `ConcurrencyConflictError`, `BusinessRuleViolation` ; `Money` (unités mineures + ISO 4217) s'il sert à au moins trois modules |
| `Application/Shared` | `ICommand<T>`, `ICommandHandler<,>`, `ICommandDispatcher`, `IQuery<T>`, `IQueryHandler<,>`, `IQueryDispatcher`, `IIdGenerator`, `ICurrentUser` |
| `Infrastructure/Shared` | `CvIaDbContext`, `TransactionalCommandDispatcher`, outbox et relais, `GuidV7IdGenerator` (`Guid.CreateVersion7()`), traduction de `23505` en `ConflictError` |
| `Api/Shared` | `DomainExceptionHandler`, `HttpCurrentUser`, en-têtes de sécurité, limiteurs de débit, CORS en liste blanche |

- **Horloge** : `TimeProvider`, injecté (`TimeProvider.System` en prod, `FakeTimeProvider` en test). Jamais `DateTime.Now`, `DateTime.UtcNow` ni `DateTimeOffset.UtcNow` dans le domaine ou un handler.
- **Identifiants** : `Guid` v7. Jamais `Guid.NewGuid()` dans le domaine ou un handler, mais `IIdGenerator`.

**Qui génère l'id :**

| Cas | Généré par |
|---|---|
| Création demandée par un écran (CV adapté dupliqué, brouillon…) | **le front** : l'id arrive dans la `Request` et passe dans la `Command` |
| Cas sensibles : compte, session, refresh token, OTP, paiement, mouvement de crédits, tâche IA, parrainage | **le backend**, par `IIdGenerator` ; un id envoyé par le client est refusé |
| Entité née d'un abonné, d'un consommateur ou d'une tâche | **le backend** |

Un id venu du front est une donnée non fiable. Une création est un `INSERT` strict (`DbSet.Add`), et un id déjà pris donne `ConflictError` (409), sans dire à qui il appartient. **Jamais `Update()` ni `Attach()` sur un objet construit à partir de la requête.**

**Concurrence optimiste** : chaque racine d'agrégat a une colonne `version` (`IsConcurrencyToken()`). Le repository pose la version lue comme valeur d'origine et l'incrémente ; `DbUpdateConcurrencyException` devient `ConcurrencyConflictError` (409). Le PRD parle de `RowVersion` ; sous PostgreSQL, c'est cette colonne `version`.

### I.6. Tâches longues : IA, lecture des liens, PDF (PRD §8)

1. L'API vérifie le solde et **réserve** les crédits, crée l'`AiJob` et répond `202 Accepted`, le tout dans une seule commande et une seule transaction.
2. Le worker exécute la tâche : prompt versionné, sortie **JSON imposée**, validation du schéma (R7), contrôle anti-invention (R5).
3. En cas de succès, une commande **débite** les crédits, enregistre le CV et sa version ainsi que le coût IA, puis le client est prévenu par SignalR (`user:<id>`).
4. En cas d'échec, une seule nouvelle tentative, puis **remboursement** de la réservation (PRD R8, PAY-03).
5. Toute tâche est idempotente et rejouable. Le statut de l'`AiJob` se **déduit** de ses étapes (skill `table-design`).

### I.7. Tests

| Niveau | Projet / dossier | Dépendances | Ce qu'il prouve |
|---|---|---|---|
| Unit | `CvIa.UnitTests/<Module>/` | aucune I/O, fakes dans `Fakes/` | les règles métier du cas d'usage |
| Intégration | `CvIa.IntegrationTests/Persistence/` | **Testcontainers** PostgreSQL, vraies migrations | le branchement d'un adapter réel |
| E2E | `CvIa.IntegrationTests/Http/` | `WebApplicationFactory<Program>` + Testcontainers | un parcours métier HTTP de bout en bout |
| Architecture | `CvIa.ArchitectureTests` | ArchUnitNET, modèle EF | couches, modules, règles des tables |

- Unit : `new XHandler(new InMemoryXRepository(), new FakeTimeProvider(...))`, sans conteneur DI et **sans Moq ni NSubstitute**.
- Les fournisseurs externes (IA, paiement, SMS) sont remplacés en E2E par des fakes qui enregistrent ce qu'ils reçoivent (`RecordingAiProvider`, `FakePaymentProvider`), via `ConfigureTestServices`.
- **Un test = une règle métier**, nommé en langage métier (`Refuses_to_generate_when_balance_is_too_low`), jamais `XHandlerTests`.
- Détail : skill `tdd`, complété par les skills officiels `dotnet-test:test-authoring` et `dotnet-test:test-review`.

### I.8. Base de données

**Construction des tables** (skill `table-design`, à charger avant de créer une table) :

1. **7 colonnes maximum par table**, tout compris. Au-delà, on découpe par sujet en tables 1-1 : même agrégat, même repository, même transaction.
2. **Un objet à plusieurs statuts n'a pas de colonne `status`** : il a une table `<x>_states` (intentions) et une table `<x>_completed_steps` (étapes terminées), en `INSERT` seul. Le statut courant se déduit. C'est le cas des `ai_jobs` et des `payments`, et de la réservation des crédits.
3. `user_id` sur chaque table qui appartient à un utilisateur ; montants en entier `bigint` (`amount_minor`) avec la devise ISO 4217 ; dates en `timestamptz` ; noms en `snake_case`, tables au pluriel.
4. **`jsonb`** : permis pour le **contenu d'un CV**, qui est un document versionné par `schema_version` (PRD §9), pour une offre extraite et pour le corps brut d'un webhook. Interdit comme fourre-tout pour contourner la règle des 7 colonnes.
5. Le **grand livre des crédits** est immuable : une correction est une nouvelle ligne.
6. La vérification automatique se fait dans `CvIa.ArchitectureTests` (`DatabaseModelRules`), sur le modèle EF : nombre de colonnes, aucune propriété `Status`, aucune clé générée par la base. Une exception se demande au user et se note dans `docs/domains.md`.

**L'agrégat n'est pas l'entité EF.** `Domain` ignore EF Core. `<X>Record` est une classe de persistance (`sealed`, propriétés `{ get; set; }`), `<X>RecordConfiguration : IEntityTypeConfiguration<<X>Record>` décrit la table, et `<X>RecordMapper` convertit (`ToDomain`, `ToRecord`).

```csharp
// Infrastructure/Cv/Persistence/EfTailoredCvRepository.cs
internal sealed class EfTailoredCvRepository(CvIaDbContext db) : ITailoredCvRepository
{
    public async Task<TailoredCv> GetOfOwner(Guid userId, Guid id, CancellationToken ct)
    {
        var record = await db.TailoredCvs.SingleOrDefaultAsync(r => r.UserId == userId && r.Id == id, ct);
        return record is null ? throw new TailoredCvNotFound(id) : TailoredCvRecordMapper.ToDomain(record);
    }

    public Task Save(TailoredCv cv, CancellationToken ct)
    {
        if (cv.IsNew)
        {
            db.TailoredCvs.Add(TailoredCvRecordMapper.ToRecord(cv));        // INSERT strict
        }
        else
        {
            var record = db.TailoredCvs.Local.Single(r => r.Id == cv.Id);   // suivi depuis GetOfOwner
            TailoredCvRecordMapper.CopyTo(cv, record);
            db.Entry(record).Property(r => r.Version).OriginalValue = cv.Version;   // verrou optimiste
            record.Version = cv.Version + 1;
        }
        db.Outbox.AddRange(OutboxMessage.From(cv.PullEvents()));
        return Task.CompletedTask;                                          // SaveChanges : le dispatcher
    }
}
```

- La configuration est explicite : type SQL de chaque colonne (`HasColumnType`), `ValueGeneratedNever()` sur les clés, `HasMaxLength`, index. Pas de navigation qui sort d'un agrégat (on garde l'id) et **pas de lazy loading** (pas de proxies).
- `UseSnakeCaseNamingConvention()` (EFCore.NamingConventions).
- Aucune logique dans EF : ni intercepteur qui modifie des données métier, ni `SaveChanges` surchargé avec des règles.

**Migrations** :

- Elles sont générées par `dotnet ef migrations add`, **relues** (le fichier C# et le SQL de `migrations script`) et rangées dans `Infrastructure/Shared/Persistence/Migrations/`.
- Relis surtout les renommages : EF peut générer `DropColumn` + `AddColumn`, donc une **perte de données**. Écris alors `RenameColumn` à la main.
- **Règle absolue** : une migration commitée ne se modifie jamais, on en ajoute une nouvelle. Jamais `EnsureCreated()`.
- `dotnet ef database update` se lance seulement sur la base locale. Ailleurs, les migrations s'appliquent au déploiement par un script idempotent, **après accord du user** (skill `optimizing-ef-core-queries`). L'app ne migre pas au démarrage.
- Une migration destructive se fait en deux temps (expand, puis contract), jamais dans la release qui en dépend.
- Historique : `docs/migrations-history.md`. Un test d'intégration échoue si le modèle a changé sans migration (`HasPendingModelChanges()`).

### I.9. Temps réel (SignalR)

Le hub `/api/v1/hubs/progress` sert à prévenir un utilisateur de l'avancement d'une tâche IA ou d'un paiement.

- La connexion est authentifiée par JWT. Le groupe `user:<id>` est rejoint **côté serveur** à partir des claims, jamais à la demande du client.
- Le message envoyé est minimal : id de la tâche, étape, sans donnée personnelle. Il part **après** la validation de la transaction ; une panne d'envoi est journalisée, jamais propagée.
- Le client relit l'état par `GET /ai-jobs/{id}` à la reconnexion. Ce qui doit être garanti passe par l'outbox, pas par SignalR.

---

## II. POINTS DE VIGILANCE BACKEND

- **Migrations** : ne jamais modifier une migration commitée, jamais `EnsureCreated()`, toujours relire le SQL.
- **Tables** : 7 colonnes au plus ; plusieurs statuts = `_states` + `_completed_steps`, jamais de colonne `status`.
- **Lectures** : une table = LINQ `AsNoTracking` avec projection, deux ou plus = SQL pur via `SqlQuery($"…")`, toujours derrière un port.
- **SQL** : jamais `FromSqlRaw`, `SqlQueryRaw` ni `ExecuteSqlRaw` avec une valeur concaténée ou interpolée.
- **Écritures** : seulement par `ICommandDispatcher`. Un seul `SaveChanges`, celui du dispatcher.
- **Propriété** : chaque accès à une ressource filtre par `UserId` issu du JWT, et la réponse est 404 si la ressource est absente ou à un autre utilisateur.
- **Domaine pur** : aucune dépendance de `CvIa.Domain`, ce que vérifient les tests d'architecture.
- **Crédits** : réservés au lancement, débités au succès, remboursés en cas d'échec ; le solde n'est jamais négatif (contrainte en base) ; le prix des packs est relu en base ; seul un webhook signé crédite.
- **IA** : le client n'appelle jamais l'IA directement ; la sortie est validée par schéma ; aucune invention (R5) ; le texte d'une offre est une entrée non fiable (injection de prompt).
- **Paramétrage par pays en base** (devise, packs, moyens de paiement, conventions de CV) : jamais dans le code.
- **`CancellationToken`** dans chaque endpoint, transmis à chaque appel asynchrone.
- **OpenAPI à jour** : chaque endpoint a son nom, son résumé et ses codes de réponse, car le front en génère ses types.
