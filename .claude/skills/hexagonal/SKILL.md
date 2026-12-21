---
name: hexagonal
description: "Architecture hexagonale (ports et adapters) + Clean Architecture + CQRS du backend .NET : où placer chaque fichier dans CvIa.Domain / Application / Infrastructure / Api, sens des dépendances, rôle de l'endpoint Minimal API, du mapper, du handler et de la Response, câblage DI des ports. À charger pour structurer un cas d'usage, ajouter un endpoint, câbler un adapter ou décider où va un fichier."
---

# Architecture hexagonale (Clean Architecture .NET)

> Références : `backend/CLAUDE.md` §I.1 à I.4. Domaine : skill `ddd`. Idiomes ASP.NET Core : skill `aspnet-stack` et skill officiel `dotnet-aspnetcore:dotnet-webapi`.

## Une seule idée

Le métier est au centre et ne connaît personne. Tout ce qui touche l'extérieur (HTTP, base, IA, Mobile Money, SMS, stockage) est un **adapter** branché sur un **port**.

```
HTTP ─► Endpoint ─► Mapper ─► Command ─► ICommandDispatcher ─► Handler ─► Agrégat
                                                                   │  └─► port ◄── Ef<X>Repository
client ◄──────────────── TypedResults ◄── Response ◄───────────────┘
```

## Où va chaque fichier

| Je crée… | Projet / dossier | Fichier |
|---|---|---|
| un agrégat, un VO, une erreur, un événement | `CvIa.Domain/<Module>/` | `TailoredCv.cs`, `Errors/`, `Events/` |
| un port d'écriture | `CvIa.Domain/<Module>/` | `ITailoredCvRepository.cs` |
| un service de domaine | `CvIa.Domain/<Module>/` | `FabricationGuard.cs` |
| une écriture | `CvIa.Application/<Module>/Commands/<UseCase>/` | `…Command.cs`, `…Response.cs`, `…Handler.cs` |
| une lecture | `CvIa.Application/<Module>/Queries/<UseCase>/` | `…Query.cs`, `…ReadModel.cs`, `I…Reader.cs`, `…Handler.cs` |
| une réaction à un événement | `CvIa.Application/<Module>/Subscribers/` | `When<Fait>.cs` |
| un port vers un fournisseur | `CvIa.Application/<Module>/Ports/` | `IPaymentProvider.cs`, `IAiProvider.cs`, `IJobOfferFetcher.cs` |
| une table et sa conversion | `CvIa.Infrastructure/<Module>/Persistence/` | `<X>Record.cs`, `<X>RecordConfiguration.cs`, `<X>RecordMapper.cs`, `Ef<X>Repository.cs` |
| l'implémentation d'une lecture | `CvIa.Infrastructure/<Module>/Readers/` | `Ef<UseCase>Reader.cs` ou `Sql<UseCase>Reader.cs` |
| un adapter de fournisseur | `CvIa.Infrastructure/<Module>/Providers/` | `CampayPaymentProvider.cs`, `HttpJobOfferFetcher.cs` |
| un endpoint | `CvIa.Api/<Module>/` | `<Module>Endpoints.cs`, `Requests/…Request.cs`, `Mappers/…Mapper.cs` |
| le câblage | `CvIa.Infrastructure/DependencyInjection.cs` et `CvIa.Api/Program.cs` | `AddInfrastructure`, `Map<Module>` |

## Sens des dépendances

`Api` dépend d'`Infrastructure`, qui dépend d'`Application`, qui dépend de `Domain`. Jamais l'inverse. Les **références de projet** l'imposent à la compilation, et `CvIa.ArchitectureTests` vérifie le reste :

| Règle | Depuis | Interdit |
|---|---|---|
| `DomainIsPure` | `CvIa.Domain` | tout namespace `Microsoft.*`, `CvIa.Application`, `CvIa.Infrastructure`, `CvIa.Api` |
| `ApplicationHasNoInfrastructure` | `CvIa.Application` | `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`, `Npgsql`, SDK externes |
| `NoForeignModuleInfrastructure` | `CvIa.*.<ModuleA>` | `CvIa.Infrastructure.<ModuleB>`, `CvIa.Api.<ModuleB>` |
| `HandlersAreSealed` | tout | handler, mapper, repository non `sealed` |
| `PersistenceIsInternal` | `CvIa.Infrastructure` | `Ef*Repository`, `*Reader` publics (`internal sealed`) |

## Qui fait quoi

1. **Endpoint** : une expression, `commands.Send(XMapper.ToCommand(id, body, user), ct)`, plus `TypedResults` si le code n'est pas 200. Il ne fait ni `new XCommand`, ni `new XResponse`, ni logique.
2. **Mapper HTTP** : méthode statique pure qui convertit la requête en `Command` ou `Query`. Le `UserId` vient d'`ICurrentUser`.
3. **Handler** : charge, appelle l'agrégat ou le service, sauve, puis **construit et retourne la `Response`**. Aucune règle métier.
4. **Agrégat** : toutes les règles, et l'enregistrement des événements.
5. **Adapter** : traduit, ne décide rien. Aucun type de SDK ne sort de `Infrastructure`, et les erreurs du fournisseur deviennent nos erreurs (`PaymentProviderUnavailable`).

Toute écriture passe par `ICommandDispatcher`, y compris depuis un webhook, une tâche de fond ou un consommateur.

## Câblage

```csharp
// CvIa.Infrastructure/DependencyInjection.cs
public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
{
    services.AddDbContext<CvIaDbContext>(o => o
        .UseNpgsql(config.GetConnectionString("CvIa"), npgsql => npgsql.EnableRetryOnFailure())
        .UseSnakeCaseNamingConvention());
    services.AddScoped<ICommandDispatcher, TransactionalCommandDispatcher>();
    services.AddScoped<ITailoredCvRepository, EfTailoredCvRepository>();
    services.AddScoped<IListTailoredCvsReader, SqlListTailoredCvsReader>();
    services.AddSingleton(TimeProvider.System);
    services.AddSingleton<IIdGenerator, GuidV7IdGenerator>();
    services.AddCvHandlers();   // AddScoped<ICommandHandler<X, XResponse>, XHandler>() par cas d'usage
    return services;
}
```

`DependencyInjection.cs` est le **seul** endroit qui lie un port à son adapter. Les handlers s'enregistrent explicitement par module (`AddCvHandlers()`) ; on ne passe à un scan par réflexion qu'à la troisième répétition (règle de trois).

## Entre modules

- Pour **écrire** ailleurs : un événement (`IDomainEvent` si la même transaction est exigée, sinon un `IIntegrationEvent` par l'outbox).
- Pour **lire** ailleurs : une query SQL ou un port de lecture.

## Checklist

- [ ] Chaque fichier est dans sa couche et `CvIa.ArchitectureTests` est vert ?
- [ ] L'endpoint tient en une expression, le mapper est à part et la `Response` est construite par le handler ?
- [ ] Le port est lié à son adapter dans `DependencyInjection.cs` seulement ?
- [ ] Aucun type de fournisseur hors de `Infrastructure` ?
