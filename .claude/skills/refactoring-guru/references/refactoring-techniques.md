# Les 6 Familles de Techniques de Refactoring — Refactoring.Guru (TypeScript / React)

Source : [https://refactoring.guru/fr/refactoring/techniques](https://refactoring.guru/fr/refactoring/techniques)

---

## 1. Composing Methods (Composition des méthodes)
*Rendre les fonctions et hooks courts, lisibles et sans duplication.*

| Technique | Quand l'appliquer | Exemple TypeScript / React |
|---|---|---|
| **Extract Method** | Un bloc de code accomplit une sous-tâche identifiable | Extraire un calcul métier ou un sous-composant JSX en fonction nommée |
| **Inline Method** | Le corps d'une fonction est aussi évident que son nom | Supprimer un wrapper trivial d'1 ligne qui n'apporte aucune abstraction |
| **Extract Variable** | Expression booléenne ou calcul complexe difficile à lire | `const isEditable = !isReadOnly && canUpdate;` |
| **Inline Temp** | Variable temporaire utilisée 1 fois sans clarifier l'intention | Remplacer `const res = getTotal(); return res;` par `return getTotal();` |
| **Replace Temp with Query** | Variable intermédiaire recalculable proprement par une fonction pure | Extraire `getRemainingBalance(invoice)` au lieu de muter une temp |
| **Split Temporary Variable** | Une même variable `let temp` sert à deux calculs distincts | Créer deux `const` immuables nommées selon leur rôle |
| **Remove Assignments to Parameters** | Réassignation directe d'un argument de fonction | Créer une nouvelle `const` au lieu de muter le paramètre |
| **Replace Method with Method Object** | Algorithme complexe avec de nombreuses variables locales interdépendantes | Isoler dans un module/classe de calcul dédié dans `domain/` |
| **Substitute Algorithm** | L'algorithme actuel est confus alors qu'une formulation plus claire existe | Remplacer une double boucle O(n²) par une `Map` O(n) |

---

## 2. Moving Features between Objects (Déplacement de fonctionnalités)
*Placer chaque donnée et comportement dans la couche/module qui en est responsable.*

| Technique | Quand l'appliquer | Exemple Frontend / Hexagonal |
|---|---|---|
| **Move Method** | Une fonction utilise surtout les données d'un autre module (`Feature Envy`) | Déplacer une règle métier d'un `.tsx` vers `modules/<m>/domain/` |
| **Move Field** | Un champ d'état est utilisé ailleurs que là où il est stocké | Déplacer un filtre local d'un slice Redux global vers `useState` ou l'URL |
| **Extract Class / Hook** | Un fichier/hook a deux responsabilités distinctes | Scinder un gros hook en `useProductFilters` + `useProductOverview` |
| **Inline Class** | Une classe/module ne fait presque rien | Fusionner une classe paresseuse dans son unique consommateur |
| **Hide Delegate** | Le client traverse une chaîne d'objets (`a.b.c.d`) | Exposer un sélecteur statique (`ProductSelector.selectCategoryName`) |
| **Remove Middle Man** | Trop de délégation passe-plat (prop-drilling) | Composer via `children` ou consommer le hook directement au bon niveau |
| **Introduce Foreign Method / Local Extension** | Besoin d'étendre une lib externe sans la modifier | Créer un adaptateur/helper dans `shared/helpers/` |

---

## 3. Organizing Data (Organisation des données)
*Remplacer les primitifs fragiles par des types métier expressifs et immuables.*

| Technique | Quand l'appliquer | Exemple TypeScript |
|---|---|---|
| **Replace Data Value with Object** | Un primitif accumule validation/formatage (`phone`, `date`, `money`) | Utiliser un Value Object (`shared/vo/`) ou un type métier dédié |
| **Replace Array with Object** | Tableau positionnel `row[0]`, `row[1]` opaque | Utiliser un objet typé `{ productId: string; price: number }` |
| **Encapsulate Field / Collection** | Mutation directe d'un tableau ou d'un objet partagé | Exposer `readonly T[]` et des fonctions de mise à jour immuables |
| **Replace Magic Number with Symbolic Constant** | Constante nue (`120`, `403`, `20`) sans sens explicite | `SCREEN_FRESH_FOR_SECONDS = 2 * 60` (`api.ts`) |
| **Replace Type Code with Class / State-Strategy** | Code string/number qui pilote de multiples branchements | Union discriminée TS + table de stratégies `Record<Type, Handler>` |
| **Duplicate Observed Data** | Logique domaine mêlée à l'état du formulaire UI | Séparer `CreateProductFormValues` (UI/Zod) et `CreateProductCommand` (domaine) |

---

## 4. Simplifying Conditional Expressions (Simplification des conditions)
*Éliminer les pyramides d'`if/else` imbriqués.*

### Avant / Après — *Replace Nested Conditional with Guard Clauses*
```ts
// ❌ Avant : pyramide imbriquée difficile à suivre
function getActionLabel(user: User | null, isLocked: boolean, isDraft: boolean) {
  if (user) {
    if (!isLocked) {
      if (isDraft) {
        return "publish";
      } else {
        return "update";
      }
    } else {
      return "locked";
    }
  }
  return "login";
}

// ✅ Après : early returns (Guard Clauses)
function getActionLabel(user: User | null, isLocked: boolean, isDraft: boolean) {
  if (!user) return "login";
  if (isLocked) return "locked";
  return isDraft ? "publish" : "update";
}
```

Autres techniques clés de cette catégorie :
- **Decompose Conditional** : extraire la condition et les branches dans des fonctions nommées (`isEligibleForDiscount(order)`).
- **Consolidate Conditional Expression** : fusionner plusieurs `if` renvoyant le même résultat en une seule fonction prédicat.
- **Consolidate Duplicate Conditional Fragments** : sortir du `if/else` le code exécuté dans toutes les branches.
- **Remove Control Flag** : remplacer `let found = false` par `return` / `break` / `.some()` / `.find()`.
- **Replace Conditional with Polymorphism** : remplacer un `switch` récurrent par une map de stratégies ou du polymorphisme.
- **Introduce Null Object** : retourner une valeur neutre sûre (`EMPTY_OVERVIEW` ou `[]`) au lieu de tester `if (x !== null)` à 12 endroits.

---

## 5. Simplifying Method Calls (Simplification des appels de méthode)
*Rendre les signatures explicites, sûres et impossibles à mal appeler.*

- **Rename Method** : nommer selon l'intention métier (`archiveProduct`, pas `updateData`).
- **Remove Parameter / Add Parameter** : supprimer tout paramètre inutilisé ; ne jamais garder un paramètre « pour plus tard ».
- **Separate Query from Modifier (CQS)** : une fonction qui lit/calcule ne mute pas d'état ; une commande qui modifie l'état est distincte d'une lecture (base de la séparation RTK Query vs Thunks).
- **Replace Parameter with Explicit Methods** : préférer `archiveProduct(id)` et `restoreProduct(id)` plutôt que `setProductArchived(id, true)` (pas de flag booléen opaque).
- **Introduce Parameter Object** : remplacer `(categoryId, status, minPrice, includeArchived, sortBy)` par un objet typé `GetAllProductsCommand`.
- **Preserve Whole Object** : passer `product` plutôt que `(product.id, product.status, product.stockQuantity)` si la fonction a besoin de plusieurs champs cohérents.
- **Replace Error Code with Exception** : dans `HttpClient` + `unwrap()`, lever `ForbiddenException` / `NotFoundException` plutôt que retourner `-1` ou `null` ambigu.

---

## 6. Dealing with Generalization (Gestion de la généralisation)
*Gérer l'héritage avec parcimonie — en React/TS, **favoriser la composition sur l'héritage**.*

- **Pull Up Method / Field** : remonter un comportement réellement commun dans une classe mère légitime (ex. `HttpClient`).
- **Push Down Method / Field** : descendre dans la seule sous-classe concernée un comportement qui ne concerne pas les autres.
- **Extract Interface** : dégager un port (`ProductGateway`) pour inverser la dépendance (DIP) et rendre testable via `FakeProductReadGateway`.
- **Collapse Hierarchy** : fusionner parent et enfant s'ils ne diffèrent presque plus.
- **Form Template Method** : garder le squelette dans la base (`HttpClient`, `CreationDialog`) et déléguer les étapes variables.
- **Replace Inheritance with Delegation** : dès qu'une sous-classe n'est pas un vrai sous-type (LSP violé) ou ne réutilise qu'une partie du parent, passer à la composition par injection.
