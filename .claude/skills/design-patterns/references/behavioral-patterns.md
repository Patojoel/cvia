# Patrons Comportementaux (Behavioral Patterns) — Refactoring.Guru

Source : [https://refactoring.guru/fr/design-patterns/behavioral-patterns](https://refactoring.guru/fr/design-patterns/behavioral-patterns)

---

## 1. Chain of Responsibility (Chaîne de responsabilité)
- **Référence** : `https://refactoring.guru/fr/design-patterns/chain-of-responsibility`
- **Intention** : Faire circuler une requête le long d'une chaîne de gestionnaires ; chacun décide de la traiter, de la transformer ou de la passer au suivant.
- **Exemple TypeScript / Redux** :
```ts
// Pipeline de middlewares Redux dans app/store/create-store.ts :
// action → staleContextMiddleware → listenerMiddleware → api.middleware → purgeCacheMiddleware → reducer
type ValidationStep<T> = (input: T) => string | null;

export const runValidationChain = <T>(input: T, steps: ValidationStep<T>[]): string | null => {
  for (const step of steps) {
    const error = step(input);
    if (error) return error;
  }
  return null;
};
```

---

## 2. Command (Commande)
- **Référence** : `https://refactoring.guru/fr/design-patterns/command`
- **Intention** : Encapsuler une demande sous forme d'objet autonome contenant toutes les informations nécessaires à son exécution (file d'attente, journalisation, annulation).
- **Usages typiques** : Cœur de la couche `usecases/` (`CreateProductCommand` + `CreateProductAsync`).
- **Exemple TypeScript** :
```ts
export interface UndoableCommand {
  execute(): void;
  undo(): void;
}
```

---

## 3. Iterator (Itérateur)
- **Référence** : `https://refactoring.guru/fr/design-patterns/iterator`
- **Intention** : Parcourir séquentiellement les éléments d'une collection sans exposer sa représentation interne (arbre, pages serveur, flux paginé).
- **Exemple TypeScript** :
```ts
export async function* iteratePages<T>(
  fetchPage: (page: number) => Promise<{ items: T[]; hasNext: boolean }>,
): AsyncGenerator<T> {
  let page = 1;
  while (true) {
    const { items, hasNext } = await fetchPage(page++);
    for (const item of items) yield item;
    if (!hasNext) break;
  }
}
```

---

## 4. Mediator (Médiateur)
- **Référence** : `https://refactoring.guru/fr/design-patterns/mediator`
- **Intention** : Réduire les dépendances chaotiques entre objets en les obligeant à communiquer uniquement via un médiateur central.
- **Usages typiques** : `listenerMiddleware` (découple les slices entre eux), bus d'événements de modales, `realtimeEvents`, hook orchestrateur d'écran coordonnant barre de filtres, KPI et tableau.

---

## 5. Memento (Mémento)
- **Référence** : `https://refactoring.guru/fr/design-patterns/memento`
- **Intention** : Sauvegarder et restaurer un état antérieur d'un objet sans révéler les détails de son implémentation interne.
- **Exemple TypeScript / Frontend** :
```ts
export class DraftHistory<T> {
  private snapshots: T[] = [];
  save(state: T) { this.snapshots.push(structuredClone(state)); }
  undo(): T | undefined { return this.snapshots.pop(); }
}
```
- **Usage** : Annuler/rétablir dans un éditeur visuel ou restaurer un brouillon de formulaire multi-étapes.

---

## 6. Observer (Observateur)
- **Référence** : `https://refactoring.guru/fr/design-patterns/observer`
- **Intention** : Définir un mécanisme d'abonnement permettant de notifier automatiquement plusieurs objets de tout événement survenant sur l'objet observé.
- **Usages typiques** : `useSyncExternalStore` sur un contexte externe, `onRealtimeEvent(type, handler)`, abonnements Redux `useAppSelector`.
- **Piège** : Toujours retourner et appeler la fonction de désabonnement (`unsubscribe`) au démontage pour éviter les fuites mémoire.

---

## 7. State (État)
- **Référence** : `https://refactoring.guru/fr/design-patterns/state`
- **Intention** : Permettre à un objet de changer de comportement lorsque son état interne change.
- **Problème résolu** : Remplacer un ensemble fragile de booléens contradictoires (`isLoading && !isError && isSubmitted && !isLocked`) par une union discriminée explicite.
- **Exemple TypeScript / React** :
```ts
type UploadState =
  | { status: "idle" }
  | { status: "uploading"; progress: number }
  | { status: "processing"; fileId: string }
  | { status: "ready"; fileId: string; url: string }
  | { status: "rejected"; reason: string };
```
- **Avantage TS** : Rend les états impossibles **irreprésentables** à la compilation.

---

## 8. Strategy (Stratégie)
- **Référence** : `https://refactoring.guru/fr/design-patterns/strategy`
- **Intention** : Définir une famille d'algorithmes, encapsuler chacun d'eux et les rendre interchangeables à l'exécution.
- **Problème résolu** : Gros `switch (mode)` pour calculer une remise, appliquer une règle de tri ou formater un export selon le mode choisi.
- **Exemple TypeScript / Frontend** :
```ts
type DiscountStrategy = (amount: number) => number;

const DISCOUNT_STRATEGIES: Record<"NONE" | "PERCENT_10" | "FLAT_5", DiscountStrategy> = {
  NONE: (amount) => amount,
  PERCENT_10: (amount) => Math.max(0, amount * 0.9),
  FLAT_5: (amount) => Math.max(0, amount - 5),
};
```

---

## 9. Template Method (Patron de méthode)
- **Référence** : `https://refactoring.guru/fr/design-patterns/template-method`
- **Intention** : Définir le squelette d'un algorithme dans une classe ou un composant socle et laisser les spécialisations définir certaines étapes sans altérer la structure globale.
- **Usages typiques** : Classe socle `HttpClient` (gère CSRF, cookies, contexte, 401) + chaque `Http*Gateway` ; `CreationDialog` (gabarit fixe header/steps/body/footer) + contenu injecté par écran.

---

## 10. Visitor (Visiteur)
- **Référence** : `https://refactoring.guru/fr/design-patterns/visitor`
- **Intention** : Séparer des algorithmes des objets sur lesquels ils opèrent, permettant d'ajouter de nouvelles opérations sans modifier les types de nœuds existants.
- **Exemple TypeScript (exhaustivité garantie par TypeScript)** :
```ts
type ReportBlock =
  | { type: "header"; title: string }
  | { type: "table"; rows: string[][] }
  | { type: "summary"; total: number };

interface ReportVisitor<R> {
  header(b: Extract<ReportBlock, { type: "header" }>): R;
  table(b: Extract<ReportBlock, { type: "table" }>): R;
  summary(b: Extract<ReportBlock, { type: "summary" }>): R;
}

export function visitBlock<R>(block: ReportBlock, visitor: ReportVisitor<R>): R {
  switch (block.type) {
    case "header": return visitor.header(block);
    case "table": return visitor.table(block);
    case "summary": return visitor.summary(block);
  }
}
```
- **Piège** : Ajouter fréquemment de nouveaux types de nœuds oblige à mettre à jour tous les visiteurs.
