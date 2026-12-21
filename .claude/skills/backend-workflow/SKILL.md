---
name: backend-workflow
description: "Processus de travail backend .NET, agile et pas à pas : un seul cas d'usage à la fois, du cadrage à la clôture, avec les agents usecase-writer, backend-architecture, backend-builder, query-perf, backend-reviewer et backend-security, et les skills officiels dotnet/skills. À charger dès que le user demande une fonctionnalité, un module ou un cas d'usage backend, ou pour reprendre le travail en cours."
argument-hint: "[cas d'usage ou module]"
---

# Processus backend : un cas d'usage à la fois

Demande : $ARGUMENTS

**Règle d'or : un seul cas d'usage en cours.** On ne commence pas le suivant tant que celui-ci n'est pas terminé. Un module se construit en plusieurs petits cas d'usage livrables, jamais d'un bloc.

## Les 7 étapes

| # | Étape | Qui | Sortie | On passe à la suite si… |
|---|---|---|---|---|
| 1 | **Cadrer** | `usecase-writer` | `docs/use-cases/UC-xxx.md`, partie 1 : métier ([modèle](templates/use-case.md)) | **le user répond aux questions et valide** |
| 2 | **Concevoir** | `backend-architecture` | même fiche, partie 2 : technique | **le user valide** |
| 3 | **Écrire** | `backend-builder` | code, tests, migration | build et tests verts |
| 4 | **Lire** | `query-perf` | query et rapport d'index | E2E vert, index vérifiés |
| 5 | **Relire** | `backend-reviewer` | constats classés | 0 bloquant |
| 6 | **Sécuriser** | `backend-security` | constats classés | 0 critique |
| 7 | **Clôturer** | session principale | docs à jour, démo | terminé (voir ci-dessous) |

- L'étape 3 ne concerne que les écritures, l'étape 4 que les lectures : saute celle qui ne s'applique pas, et dis-le.
- L'étape 5 se fait toujours en mode **full** et se saute en mode **light**.
- L'étape 6 se fait dans les deux modes, dès que le périmètre critique du `CLAUDE.md` racine est touché.
- Les agents passent **l'un après l'autre** : chacun part du résultat du précédent.
- Un constat bloquant retourne à `backend-builder`, puis **seule la partie corrigée** est relue. Après deux allers-retours sans solution, demande au user.

## 1. Cadrer

Lis `docs/backlog.md`. Si un cas d'usage est en cours, finis-le d'abord ou demande au user. Sinon, passe le suivant dans « En cours » et confie sa fiche à `usecase-writer`. Si le module n'est pas encore découpé, demande-lui d'abord le découpage.

Un cas purement technique (UC-000, le socle) n'a pas de partie métier : passe à l'étape 2 avec `docs/checklists.md`.

**Prêt** quand :

- [ ] il tient en une phrase : « En tant que … je veux … pour … » ;
- [ ] il contient une seule action ; s'il faut un « et », coupe-le en deux ;
- [ ] ses refus sont connus (qui n'a pas le droit, quel état l'interdit, solde insuffisant) et chaque règle a un exemple et un scénario ;
- [ ] son coût en crédits est connu (PRD §5) ;
- [ ] aucune question ouverte ne change les règles ;
- [ ] ce dont il dépend est terminé.

S'il manque une règle métier, **demande au user**. Ne l'invente pas.

## 2 à 6. Déléguer

Chaque consigne contient : le mode (full ou light), l'identifiant UC et son fichier, le périmètre exact, et le contenu attendu du rapport. Les agents ne voient pas la conversation.

**Validation de la conception** : présente au user, en bref, les tables, les étapes du cycle de vie, les endpoints et les questions ouvertes. Attends son accord **avant tout code** : corriger une table ici coûte une minute, après la migration une journée.

**Un rapport n'est pas une preuve** : relis le diff et relance build et tests avant d'annoncer un résultat.

## 7. Clôturer

**Terminé** quand :

- [ ] chaque règle est testée et le **nombre** de tests exécutés a été lu ;
- [ ] `dotnet build` (0 avertissement), `dotnet format --verify-no-changes` et `CvIa.ArchitectureTests` sont verts ;
- [ ] la migration est relue et les données de démo ajoutées ;
- [ ] il reste 0 bloquant et 0 critique, et le reste est noté dans le backlog ;
- [ ] `CvIa.Api.http` contient un appel par nouvel endpoint ;
- [ ] `docs/domains.md`, `docs/events.md`, `docs/glossaire.md` et `docs/migrations-history.md` sont à jour s'ils sont concernés ;
- [ ] le backlog est à jour.

Montre ensuite au user ce qui marche (requête et réponse réelles), propose un commit et le cas d'usage suivant. Ne l'enchaîne pas sans son accord.

## Les principes, étape par étape

| Sigle | Ce qu'il impose ici | Étape | Skill du projet | Skill officiel |
|---|---|---|---|---|
| **DDD** | les mots et les règles du métier dans l'agrégat | 2, 3 | `ddd` | aucun |
| **CQRS** | écrire et lire par deux chemins séparés | 2, 3, 4 | `hexagonal`, `ef-query` | `dotnet-data:optimizing-ef-core-queries` |
| **TDD** | le test rouge avant le code, une règle à la fois | 3, 4 | `tdd` | `dotnet-test:test-authoring` |
| **SOLID** | une classe, une raison de changer ; dépendre des ports | 3, 5 | `clean-code` | aucun |
| **KISS / YAGNI** | la solution la plus simple, rien « pour plus tard » | 2, 3, 5 | `clean-code` | aucun |
| **DRY** | factoriser à la troisième répétition réelle, pas avant | 3, 5 | `clean-code` | `dotnet:csharp-refactoring` |
| **ACID** | une commande = une transaction = un `SaveChanges` | 3 | `aspnet-stack` | aucun |
| **HTTP** | codes, `TypedResults`, ProblemDetails, OpenAPI | 2, 3 | `aspnet-stack` | `dotnet-aspnetcore:dotnet-webapi` |
| **Propriété** | chaque donnée filtrée par `UserId` | 3, 6 | `security` | aucun |
