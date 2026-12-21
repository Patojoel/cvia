---
name: tdd
description: "Tests du backend .NET pilotés par le métier : une règle = un test, rouge d'abord, trois niveaux (unit xUnit sur fakes écrits à la main, intégration sur PostgreSQL réel par Testcontainers, E2E HTTP par WebApplicationFactory) plus tests d'architecture. À charger avant d'écrire tout code applicatif et avant d'écrire ou modifier un test. Complète les skills officiels dotnet-test:test-authoring et dotnet-test:test-review."
---

# TDD : développement piloté par les tests (.NET)

> Référence : `backend/CLAUDE.md` §I.7. Règle du projet : **un changement non testé n'est pas terminé.**
> Skills officiels : `dotnet-test:test-authoring` (écrire les tests, câbler un projet de test), `dotnet-test:test-review` (qualité), `dotnet-test:dotnet-testability` (coutures : `TimeProvider`, `IHttpClientFactory`), `dotnet-test:dotnet-test-runner` (filtres, zéro test exécuté, couverture). **Les règles ci-dessous priment** : fakes et non mocks.

## On teste un comportement métier, jamais un fichier

- **Pars de la règle, pas de la classe.** Énonce-la en une phrase métier : « un CV adapté n'est pas généré si le solde est insuffisant », « un utilisateur ne voit pas les CV d'un autre ». Une règle = un test, ou quelques cas limites de cette règle.
- **Nomme par le comportement.** La classe de test porte la capacité métier (`CreditReservationTests`, `TailoredCvVisibilityTests`), jamais le nom d'un fichier de production (`ReserveCreditsHandlerTests`). La méthode énonce la règle : `Refuses_to_reserve_more_credits_than_available`.
- **Given / When / Then** en vocabulaire métier : mise en place par des builders, **une** action, puis l'effet attendu.
- **Asserte le résultat métier** (la `Response`, l'état relu, le refus et son `Code`, l'événement enregistré), jamais le nombre d'appels à un repository ni une méthode interne.
- **Une sortie vers l'extérieur est un comportement** : SMS envoyé, appel IA, paiement initié, message SignalR. Elle se vérifie sur un **fake qui enregistre** (`RecordingSmsSender`, `RecordingAiProvider`).
- **Un test qui casse au refactoring sans changement de comportement est un mauvais test.**

## Cycle

1. **Liste les règles d'abord**, en phrases métier, refus compris (les refus avant les cas passants).
2. **Une règle à la fois : rouge, vert, nettoyage.** Écris **un** test, annonce la raison d'échec attendue avant de le lancer, puis **vois-le échouer sur une assertion métier** (pas sur une erreur de compilation). Écris le minimum pour passer au vert, puis nettoie sous couverture.
3. Passe à la règle suivante jusqu'à épuiser la liste.

**Ordre des niveaux** : unit, puis intégration, puis E2E. **Exception : un QueryHandler se teste en E2E seulement**, avec un test écrit avant la requête.

En C#, « rouge sur une assertion » demande parfois de créer d'abord la signature vide (`throw new NotImplementedException()` interdit au commit) pour que le test compile.

## Écrire le test

- La **valeur attendue est calculée à la main**, en dur (`Assert.Equal(7, balance)` pour 10 − 3). Jamais recopiée de la sortie du code.
- Le test est **lisible avant d'être factorisé** : les builders portent les valeurs par défaut, et ce qui compte pour la règle s'écrit dans le test. Pas de `if`, pas de boucle : `[Theory]` + `[InlineData]` où chaque ligne est un cas.
- Le test est **déterministe** :
  - l'heure vient de `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`), jamais de `DateTime.UtcNow` dans le code testé ;
  - les ids sont fixés par le test ou par `SequentialIdGenerator` ;
  - aucun état partagé entre tests.
- **La doublure se branche depuis le test** : le test construit le fake, lui donne son état et le passe au handler.
- **Un test de droit s'exécute avec l'autorisation réellement active** : un vrai JWT émis par l'API de test, jamais un en-tête qui court-circuite. Les refus se testent en table de cas (`[Theory]`).
- **Si un E2E échoue sans qu'aucun test plus bas n'ait rougi**, il y a un trou : écris d'abord le test unit ou d'intégration qui l'aurait attrapé.

## Les niveaux

### 1. Unit : `tests/CvIa.UnitTests/<Module>/`

- Instancie **directement** le handler : `new GenerateTailoredCvHandler(new InMemoryCreditAccounts(), recordingAi, fakeTime, ids)`. Pas de conteneur DI.
- **Aucun framework de mock** (Moq, NSubstitute, FakeItEasy) : un **fake** écrit à la main dans `Fakes/`.
- **Le fake reproduit ce que l'intégration prouve** : filtre par `UserId`, unicité, version, suppression logique.
- Les données viennent de **builders** (`Builders/ATailoredCv.cs`, utilisé ainsi : `ATailoredCv.OwnedBy(userId).Build()`).
- Erreur métier : `await Assert.ThrowsAsync<InsufficientCredits>(() => handler.Handle(cmd, ct))`, ou une assertion sur le `Code`.
- Le `CancellationToken` vient de `TestContext.Current.CancellationToken` (xUnit v3).

### 2. Intégration : `tests/CvIa.IntegrationTests/Persistence/`

- **Rôle : prouver le branchement avec l'extérieur sur la vraie dépendance** (repository EF et SQL contre PostgreSQL, outbox, stockage).
- **Testcontainers** (`Testcontainers.PostgreSql`), avec l'image de la version déployée (`postgres:17`), démarré **une fois par lancement** (`IAsyncLifetime` dans une fixture d'assemblage). Chaque classe de test a sa base, créée par les **vraies migrations** (`Database.MigrateAsync()`), jamais par `EnsureCreated`.
- À prouver ici : un `Add` sur un id déjà pris donne `ConflictError`, une version périmée donne `ConcurrencyConflictError`, une intention ne se termine qu'une fois, le solde n'est jamais négatif (contrainte), et `HasPendingModelChanges()` est faux.

### 3. E2E : `tests/CvIa.IntegrationTests/Http/`

- `WebApplicationFactory<Program>`, avec la chaîne de connexion du conteneur et `ConfigureTestServices` **seulement pour les frontières externes** : `FakeTimeProvider`, `RecordingSmsSender`, `RecordingAiProvider`, `FakePaymentProvider`, `FakeJobOfferFetcher`.
- Un test suit **un parcours métier** (inscription par OTP, création du CV global, collage d'une offre, génération du CV adapté, débit des crédits) avec un vrai JWT obtenu par le parcours d'authentification de test.
- C'est le **seul niveau de test des QueryHandlers**.

### 4. Architecture : `tests/CvIa.ArchitectureTests/`

Couches, modules et conventions (ArchUnitNET), plus les règles des tables sur le modèle EF (skill `table-design`).

## Exécuter les tests

Les tests d'intégration et E2E exigent que Docker soit démarré. Toujours depuis `backend/` : `global.json` y active Microsoft.Testing.Platform (xUnit v3) ; depuis la racine, `dotnet test` échoue.

```bash
cd backend
dotnet test --project tests/CvIa.UnitTests --filter-namespace "*.<Module>*"
dotnet test --project tests/CvIa.IntegrationTests --filter-namespace "*.<Module>*"
dotnet test --project tests/CvIa.ArchitectureTests
dotnet test --solution CvIa.slnx
```

Filtres disponibles : `--filter-namespace`, `--filter-class`, `--filter-method` (jokers `*`). La syntaxe VSTest `--filter "FullyQualifiedName~…"` ne marche pas ici.

## Règles pratiques

- Ne désactive jamais un test (`Skip = "..."`) pour « faire passer » : corrige la cause.
- Lance **au minimum** les tests du module modifié, et la suite entière si `Shared` est touché.
- N'affirme jamais qu'un test passe sans l'avoir exécuté.
- **Lis le nombre de tests exécutés** dans la sortie (« Total tests: N », « Passed! - Failed: 0, Passed: N »). « No test is available » ou `0` est un faux vert.

## Checklist

- [ ] Liste des règles écrite avant le premier test, refus compris ?
- [ ] Chaque test énonce une règle métier (classe et méthode), pas un fichier de production ?
- [ ] Assertions sur un effet observable ?
- [ ] Un test à la fois, écrit **avant** le code et vu rouge sur une assertion ?
- [ ] Ordre : unit, intégration, E2E (QueryHandler : E2E seul) ?
- [ ] Valeurs attendues calculées à la main ; horloge et ids fixés ?
- [ ] Unit = fakes écrits à la main, aucun Moq ni NSubstitute, aucune I/O ?
- [ ] Intégration = vraie base par Testcontainers et vraies migrations ?
- [ ] Droits et propriété testés avec un vrai JWT, en table de cas ?
- [ ] Nombre de tests exécutés lu dans la sortie ?
