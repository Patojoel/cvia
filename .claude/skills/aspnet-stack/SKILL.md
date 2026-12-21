---
name: aspnet-stack
description: "Idiomes .NET 10 / ASP.NET Core du backend : Program.cs, Minimal APIs, validation intégrée, JSON strict, ProblemDetails, JWT, rate limiting, dispatcher transactionnel EF Core + Npgsql, outbox, tâches de fond, SignalR, options validées, Central Package Management. Contient le code de référence du socle Shared. À charger avant d'écrire ou modifier du code dans backend/src. Complète le skill officiel dotnet-aspnetcore:dotnet-webapi."
---

# ASP.NET Core (.NET 10) : idiomes et socle

> Références : `backend/CLAUDE.md` §I. Une API récente se vérifie sur learn.microsoft.com, pour la version installée, avant son premier usage. Pour la forme d'un endpoint, charge aussi le skill officiel `dotnet-aspnetcore:dotnet-webapi`.

## Projet et compilation

- `Directory.Build.props` : `net10.0`, `Nullable` à `enable`, `ImplicitUsings` à `enable`, `TreatWarningsAsErrors` à `true`, `AnalysisLevel` à `latest-recommended`, `EnforceCodeStyleInBuild` à `true`, `GenerateDocumentationFile` à `true` (les `/// <summary>` vont dans l'OpenAPI).
- **Central Package Management** : toutes les versions sont dans `Directory.Packages.props`, et un `.csproj` ne porte jamais de `Version=` (skill officiel `dotnet-nuget:convert-to-cpm`). `dotnet add package` écrit au bon endroit.
- Pas de `#pragma warning disable` ni de `!` (null-forgiving) sans justification sur la ligne.
- Les classes sont `sealed` par défaut, et les types de persistance et adapters sont `internal`.

## Program.cs (référence)

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<JwtOptions>().BindConfiguration("Jwt").ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddApplication();                                  // handlers
builder.Services.AddInfrastructure(builder.Configuration);          // EF Core, adapters

builder.Services.AddValidation();                                   // .NET 10 : annotations sur les Request
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    o.SerializerOptions.PropertyNameCaseInsensitive = false;
    o.SerializerOptions.AllowDuplicateProperties = false;
    o.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddAuthentication().AddJwtBearer();               // options liées depuis "Authentication:Schemes:Bearer"
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())  // fermé par défaut
    .AddPolicy("Admin", p => p.RequireRole("admin"));
builder.Services.AddRateLimiter(o => { /* "otp", "ai", "public" : voir le skill security */ });
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddHealthChecks().AddDbContextCheck<CvIaDbContext>();
builder.Services.AddSignalR();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (!app.Environment.IsProduction()) app.MapOpenApi().AllowAnonymous();
app.MapHealthChecks("/health").AllowAnonymous();

var api = app.MapGroup("/api/v1");
api.MapIdentity();
api.MapCv();
// …
app.MapHub<ProgressHub>("/api/v1/hubs/progress");

app.Run();

public partial class Program;                                        // pour WebApplicationFactory<Program>
```

## Endpoints

- Un fichier `<Module>Endpoints.cs` par module, avec une méthode d'extension `Map<Module>(this IEndpointRouteBuilder)` et un `MapGroup` par ressource.
- Les retours utilisent `TypedResults`, avec un type explicite `Results<Ok<T>, NotFound>` quand il y en a plusieurs, et des métadonnées `WithName`, `WithSummary` et `Produces*`.
- `CancellationToken` est un paramètre de chaque endpoint, transmis au dispatcher.
- On n'utilise jamais `HttpContext` hors de `Api/Shared` : l'utilisateur vient d'`ICurrentUser`.
- **Upload** : `IFormFile` avec `.DisableAntiforgery()` seulement si l'authentification se fait par en-tête Bearer, et une limite de taille par endpoint (`[RequestSizeLimit]` ou `WithMetadata(new RequestSizeLimitAttribute(10_485_760))`).
- **Webhook** : `AllowAnonymous`, lecture du **corps brut** (`request.EnableBuffering()`, puis lecture du flux) avant toute désérialisation, pour vérifier la signature.

## Dispatcher transactionnel (`Infrastructure/Shared/Persistence`)

```csharp
internal sealed class TransactionalCommandDispatcher(
    IServiceProvider services, CvIaDbContext db, ILogger<TransactionalCommandDispatcher> logger) : ICommandDispatcher
{
    public async Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken ct)
    {
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResponse));
        dynamic handler = services.GetRequiredService(handlerType);
        if (db.Database.CurrentTransaction is not null) return await handler.Handle((dynamic)command, ct);  // commande imbriquée

        var started = Stopwatch.GetTimestamp();
        var strategy = db.Database.CreateExecutionStrategy();
        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                TResponse response = await handler.Handle((dynamic)command, ct);
                await db.SaveChangesAsync(ct);                 // le seul SaveChanges ; 23505 devient ConflictError
                await tx.CommitAsync(ct);
                return response;
            });
        }
        finally
        {
            logger.LogInformation("Command {Command} handled in {ElapsedMs} ms",
                command.GetType().Name, Stopwatch.GetElapsedTime(started).TotalMilliseconds);   // jamais le contenu
        }
    }
}
```

`dynamic` est toléré ici seulement ; on peut le remplacer par un wrapper générique mis en cache le jour où il gêne. Le dispatcher traduit `DbUpdateException` avec `PostgresException { SqlState: "23505" }` en `ConflictError`, et `DbUpdateConcurrencyException` en `ConcurrencyConflictError`.

## Agrégat et événements (`Domain/Shared`)

```csharp
public abstract class AggregateRoot(bool isNew, int version)
{
    private readonly List<IDomainEvent> _events = [];
    public bool IsNew { get; } = isNew;
    public int Version { get; } = version;
    protected void Record(IDomainEvent @event) => _events.Add(@event);
    public IReadOnlyList<IDomainEvent> PullEvents() { var e = _events.ToArray(); _events.Clear(); return e; }
}

public interface IDomainEvent { DateTimeOffset OccurredAt { get; } }
public interface IIntegrationEvent : IDomainEvent { string Type { get; } }   // ex. "billing.payment_confirmed"
```

## Outbox et tâches de fond

- Le repository ajoute un `OutboxMessage` (id, type, payload `jsonb`, `occurred_at`) par `IIntegrationEvent`, dans la transaction du dispatcher.
- Le relais (`BackgroundService` dans `CvIa.Worker`) réserve les messages par `SELECT … FOR UPDATE SKIP LOCKED`, les livre, puis les supprime. Il fait 10 essais au plus, avec un délai croissant. Le consommateur est idempotent (`processed_events`).
- Une **tâche IA** est un `AiJob` en base. Le worker la prend de la même façon (`SKIP LOCKED`), sans file externe au départ. Hangfire se décide au premier cas d'usage qui en a besoin.
- On utilise `IHttpClientFactory` (clients typés), jamais `new HttpClient()`, avec la résilience `Microsoft.Extensions.Http.Resilience` (`AddStandardResilienceHandler`) sur les fournisseurs externes.

## IA (`Ai`)

- Le port `IAiProvider` vit dans `Application/Ai/Ports` et l'adapter s'appuie sur `Microsoft.Extensions.AI` (`IChatClient`). Le choix du fournisseur et du modèle est une question ouverte du PRD : charge le skill officiel `dotnet-ai:technology-selection`.
- La sortie est structurée (`GetResponseAsync<T>` ou un schéma JSON imposé), puis **validée** ; en cas d'échec, une seule nouvelle tentative (R7).
- Le prompt est versionné (`prompt_version` enregistré avec l'`AiJob`), et les tokens et le coût sont enregistrés par action (PRD §7).

## Configuration

- Les options sont typées et validées au démarrage (`ValidateDataAnnotations().ValidateOnStart()`), ce qui fait échouer le démarrage si une valeur manque.
- Les secrets sont dans `dotnet user-secrets` en local et les variables d'environnement ailleurs, **jamais dans un `appsettings*.json` commité**.
- Les logs passent par Serilog en JSON, avec masquage (`phone`, `email`, `otp`, `token`, `authorization`, contenu de CV).

## Checklist

- [ ] Aucune version de paquet dans un `.csproj` ; build sans avertissement ?
- [ ] Écriture par `ICommandDispatcher`, un seul `SaveChanges` ?
- [ ] Endpoint : autorisation explicite ou politique de repli, validation de la `Request`, `CancellationToken`, `TypedResults`, OpenAPI ?
- [ ] Option de configuration validée au démarrage, secret hors du dépôt ?
- [ ] `IHttpClientFactory` et résilience sur chaque appel externe ?
