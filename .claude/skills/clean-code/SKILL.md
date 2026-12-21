---
name: clean-code
description: "Qualité du code C# au niveau classe et méthode : SOLID comme détecteur de problèmes, KISS, YAGNI, DRY à la troisième répétition, nullabilité sans échappatoire, records et sealed, async correct, commentaires rares. À charger avant d'écrire, relire ou refactorer du code, en complément de ddd et hexagonal."
---

# Clean code : SOLID, patterns, anti-overengineering (C#)

> Ce skill complète `ddd` et `hexagonal` (la structure) au niveau **classe et méthode**. Le fil rouge : **la chose la plus simple qui fait passer le test**. On n'ajoute une abstraction que pour un besoin **présent et nommé**.

## SOLID : des détecteurs de problèmes, pas une cérémonie

L'architecture en couvre déjà une partie : **DIP** par les ports liés dans `DependencyInjection.cs`, **SRP** par un handler par cas d'usage, **ISP** par des repositories focalisés, **LSP** par des adapters EF et des fakes interchangeables. Ne les rejoue pas, cherche ce qui reste :

- **SRP** : une classe a **deux raisons de changer**. Par exemple, un handler qui valide, calcule le score, appelle l'IA, débite et envoie un SMS. Sépare-la.
- **OCP** : un `switch` sur un type destiné à grossir (fournisseurs de paiement). Utilise une table de stratégies (`IPaymentProvider` par clé) **si** les cas se multiplient vraiment ; sinon une expression `switch` exhaustive suffit.
- **LSP** : un fake ou un adapter qui lève `NotSupportedException`. C'est le port qui est mauvais.
- **ISP** : un gros port dont chaque client n'utilise qu'une part. Scinde-le.
- **DIP** : du code métier qui fait `new HttpClient()`, `DateTime.UtcNow` ou `Guid.NewGuid()`. Injecte un port, `TimeProvider` ou `IIdGenerator`.

## Patterns : seulement sur une force nommée

Applique un pattern **uniquement** si tu peux nommer la force présente. **Un pattern non justifié est un problème.** Ceux qui collent au code : **fabrique statique** (`TailoredCv.GenerateFrom`), **value object** (`Money`, `PhoneNumber`), **décorateur** (`TransactionalCommandDispatcher`), **observer** (abonnés), **builder** (tests), **adapter** (SDK externe), **stratégie** (routeur de paiement par pays et moyen, PRD §6).

## Garde-fous contre l'overengineering

- **YAGNI et KISS** : code le besoin d'aujourd'hui, sans paramètre ni option « pour plus tard ». Pas de MediatR, d'AutoMapper ou de Scrutor par réflexe.
- **DRY par la règle de trois** : pas d'abstraction avant la **troisième** occurrence réelle.
- **Test décisif** : avant d'abstraire, peux-tu nommer le **deuxième usage concret et présent** ? Si non, garde le code en ligne.
- **Interfaces** : un **port** garde une interface même avec une seule implémentation (le fake est la deuxième). Une **classe interne**, non.
- **Génériques** : un type générique doit avoir au moins deux instanciations réelles.
- **Simplicité** : une méthode `static` pure plutôt qu'une classe sans état ; **supprime avant d'ajouter**.
- Pas de dossier `Helpers/`, `Utils/` ni `Common/` fourre-tout. Une fonction vit à côté de son seul usage.
- Le mapping se fait **à la main** (méthodes statiques `ToCommand`, `ToDomain`, `ToRecord`), sans AutoMapper.

## C# strict, sans échappatoire

- Garde `Nullable` activé. Le `!` (null-forgiving), `#nullable disable` et `#pragma warning disable` sont interdits sans justification écrite sur la ligne.
- Valide aux frontières (la `Request`), puis fais confiance aux types à l'intérieur, sans revalidation défensive partout.
- Les états sont des types (hiérarchie scellée ou `switch` exhaustif sur un `enum` fermé), pas des booléens combinés.
- `sealed` par défaut ; `record` pour les données immuables ; `readonly record struct` pour un petit VO ; `required` et `init` pour les DTO ; `IReadOnlyList<T>` exposé.
- Préfère les constructeurs primaires pour l'injection, et `internal` pour ce qui ne sort pas du projet.
- **Async** : `async` de bout en bout ; jamais `.Result`, `.Wait()` ni `async void` ; `CancellationToken` transmis ; `Task.WhenAll` seulement sur des opérations indépendantes, **jamais sur un même `DbContext`**. Pas de `ConfigureAwait(false)` en ASP.NET Core.
- Les exceptions sont réservées à l'exceptionnel et aux règles métier nommées. Jamais de `catch (Exception)` qui avale l'erreur ; un `catch` ne sert qu'à traduire (par exemple 23505 en `ConflictError`).
- `IDisposable` s'utilise avec `using` ou `await using` ; `IHttpClientFactory` pour HTTP.

## Commentaires : par défaut, on n'en écrit pas

**Le code** dit ce qu'il fait, **git** dit ce qui a changé et **`docs/*.md`** dit pourquoi l'architecture est ainsi. Il ne reste au commentaire que **l'invariant qui ne se déduit pas du code et dont l'ignorance casse quelque chose**.

Les `/// <summary>` sont **obligatoires** sur les `Request`, `Response` et `ReadModel` exposés, car ils alimentent l'OpenAPI. Ailleurs, la règle ci-dessus s'applique.

Sont **interdits** : le journal des modifications, la paraphrase de la ligne, la pédagogie sur EF ou ASP.NET, une XML doc qui reformule la signature, le code commenté et la mise en scène (capitales, emojis, symboles d'alerte en série). Un commentaire tient en 3 lignes au plus.

## Limites concrètes (garde-fous, pas dogme)

- Des méthodes courtes, **3 paramètres positionnels au plus** (au-delà, un record), aucun **paramètre booléen** : écris `Activate()` plutôt que `SetActive(true)`.
- Des retours anticipés (early return) plutôt que de l'imbrication, sur 2 ou 3 niveaux au plus.
- Des noms tirés du **langage métier** (glossaire) : `PascalCase` pour les types et membres, `_camelCase` pour les champs privés, un fichier par type public, nommé comme lui.

## Avant de conclure

- [ ] Chaque abstraction ajoutée répond-elle à un besoin **présent** ?
- [ ] As-tu supprimé ce qui est devenu mort ?
- [ ] Aucun `!`, `.Result` ni `catch` qui avale l'erreur sans justification ?
- [ ] Les commentaires restants passent-ils le test « qu'est-ce qui casse sans lui » ?
