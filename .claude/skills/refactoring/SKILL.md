---
name: refactoring
description: "Refactoring sûr du backend .NET : changer la structure sans changer le comportement, sous tests verts, par petits pas, avec dotnet build, dotnet format et tests d'architecture. À charger quand la tâche est de refactorer, nettoyer, simplifier ou migrer un module existant. S'appuie sur le skill officiel dotnet:csharp-refactoring."
---

# Refactoring : comportement préservé, sous tests

> Refactorer, c'est changer la **structure** sans changer le **comportement observable**. La sûreté vient des **tests** et du compilateur. Charge le skill officiel **`dotnet:csharp-refactoring`**, qui couvre les pièges propres au C# (`#if`, partials générés, noms lus par réflexion ou configuration). Ce skill ajoute les règles du projet.

## Règle d'entrée : pas de refactoring sans filet

- Si le code visé est **couvert** (unit sur fakes, intégration, E2E), refactore sous couverture.
- Sinon, écris d'abord des **tests de caractérisation** qui figent le comportement **actuel**, bugs compris, au niveau le plus haut qui reste stable (souvent l'E2E HTTP). Voir le skill `tdd`.

## Protocole

1. Vérifie que `dotnet build` (0 avertissement), les tests et `CvIa.ArchitectureTests` sont verts **avant** de commencer.
2. Avance par **petits pas** : une transformation à la fois (extraire une méthode, introduire un VO, déplacer une règle du handler vers l'agrégat, remplacer un appel entre modules par un événement), **jamais** structure et comportement dans le même pas.
3. Relance les tests **après chaque pas**. Au moindre rouge, reviens en arrière (`git restore`) plutôt que de réparer en avant.
4. Un commit par pas (`refactor(<module>): …`).
5. Le **comportement final est identique**, y compris le contrat HTTP (`Response`, ProblemDetails et `code`, document OpenAPI), les événements (`Type` et contenu) et le schéma de base. Un changement de schéma n'est pas un refactoring : il demande une migration et un test d'intégration.

Outils qui sécurisent un pas : le renommage par le serveur de langage (LSP C#), `dotnet build` après chaque déplacement, `dotnet format`, et l'analyse de code mort (IDE0051, IDE0052).

## Quand refactorer, et quand s'abstenir

- **Oui** : un problème **bloque** un changement à venir, ou il est **avéré** et répété (règle de trois).
- **Non** : un refactoring **spéculatif**, ou qui **ajoute** une abstraction sans besoin présent.

## Cibles

Handler obèse, endpoint gras, règle métier dans un mapper ou un abonné, `if` sur un snapshot dans un handler, référence EF Core dans `Domain`, `DateTime.UtcNow` ou `Guid.NewGuid()` dans le domaine, `SaveChanges` hors du dispatcher, table de plus de 7 colonnes, champ `Status`, `SqlQueryRaw` interpolé, N+1, `.Result` ou `.Wait()`, appel direct au handler d'un autre module, mock à la place d'un fake.

## Montées de version (.NET, EF Core)

Une montée de version majeure est un refactoring : branche dédiée, lecture du guide officiel (skills `dotnet-upgrade:*` et `dotnet:dotnet-breaking-changes`), un pas par rupture, suite complète verte à chaque pas, aucune fonctionnalité mêlée.

## Périmètre

- Ne mélange pas refactoring et fonctionnalité dans le même commit : deux intentions, deux passes.
- Reste dans le module demandé, et signale les problèmes voisins sans les traiter.

## Avant de conclure

- [ ] Comportement inchangé, avec les mêmes assertions qu'avant ?
- [ ] Chaque pas est atomique et commité ?
- [ ] Build, format et tests d'architecture sont verts ?
- [ ] Rien de **plus complexe** n'a été ajouté au nom du « propre », et le code mort est supprimé ?
