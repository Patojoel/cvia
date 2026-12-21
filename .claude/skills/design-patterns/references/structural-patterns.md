# Patrons Structurels (Structural Patterns) — Refactoring.Guru

Source : [https://refactoring.guru/fr/design-patterns/structural-patterns](https://refactoring.guru/fr/design-patterns/structural-patterns)

---

## 1. Adapter (Adaptateur)
- **Référence** : `https://refactoring.guru/fr/design-patterns/adapter`
- **Intention** : Permettre à des objets aux interfaces incompatibles de collaborer.
- **Problème résolu** : Le format d'une API backend, d'une librairie tierce ou d'un composant partagé ne correspond pas au modèle attendu par le module.
- **Exemple TypeScript / Frontend** :
```ts
// Adapte une entité domaine vers le ViewModel attendu par un composant partagé
export const toSelectOption = (product: ProductEntity): SelectOption => ({
  id: product.id,
  value: product.id,
  label: `${product.name} (${product.sku})`,
});
```
- **Usages typiques** : `infra/repo/Http*Gateway.ts` (adapte `HttpClient` au port `*Gateway`), `infra/adapters/*Adapter.ts`.

---

## 2. Bridge (Pont)
- **Référence** : `https://refactoring.guru/fr/design-patterns/bridge`
- **Intention** : Découpler une abstraction de son implémentation afin que les deux puissent évoluer indépendamment.
- **Problème résolu** : Explosion combinatoire de classes (ex. `PdfSalesReport`, `CsvSalesReport`, `PdfInventoryReport`, `CsvInventoryReport` → 2 axes indépendants : *Contenu* × *Format d'export*).
- **Exemple TypeScript / Frontend** :
```ts
interface ReportWriter {
  writeHeader(title: string): void;
  writeRow(cells: string[]): void;
  output(): Blob;
}

class TableReport {
  constructor(private readonly writer: ReportWriter) {}
  generate(title: string, rows: string[][]): Blob {
    this.writer.writeHeader(title);
    rows.forEach((r) => this.writer.writeRow(r));
    return this.writer.output();
  }
}
```
- **Piège** : Sur-découpage inutile s'il n'y a qu'un seul axe de variation.

---

## 3. Composite
- **Référence** : `https://refactoring.guru/fr/design-patterns/composite`
- **Intention** : Composer des objets en structures arborescentes afin de manipuler uniformément les éléments simples (feuilles) et les groupes (composites).
- **Problème résolu** : Calculs ou rendus récursifs sur des hiérarchies (menu de navigation imbriqué, arborescence de dossiers/catégories, règles de permissions).
- **Exemple TypeScript / React** :
```ts
export type NavNode =
  | { kind: "link"; id: string; label: string; to: string }
  | { kind: "group"; id: string; label: string; children: NavNode[] };

export const filterVisibleNodes = (
  nodes: NavNode[],
  isAllowed: (id: string) => boolean,
): NavNode[] =>
  nodes.flatMap((node) => {
    if (node.kind === "link") return isAllowed(node.id) ? [node] : [];
    const children = filterVisibleNodes(node.children, isAllowed);
    return children.length > 0 ? [{ ...node, children }] : [];
  });
```

---

## 4. Decorator (Décorateur)
- **Référence** : `https://refactoring.guru/fr/design-patterns/decorator`
- **Intention** : Attacher dynamiquement des comportements supplémentaires à un objet en le plaçant dans un wrapper compatible.
- **Problème résolu** : Combiner des comportements orthogonaux (RBAC, état `busy`, retry, logging, gestion 403/404) sans multiplier les sous-classes.
- **Exemple TypeScript / React** :
```tsx
// Décorateur fonctionnel (ex. gatewayQuery / mesure de latence) :
const withTiming = <A, R>(fn: (arg: A) => Promise<R>) => async (arg: A): Promise<R> => {
  const start = performance.now();
  try { return await fn(arg); }
  finally { console.debug(`Elapsed: ${performance.now() - start}ms`); }
};

// Décorateur déclaratif React :
<ProtectedRoute action={PermissionAction.READ} resource={APP_RESOURCE.PRODUCTS}>
  <Busy busy={isFetching}>
    <ProductTable rows={rows} />
  </Busy>
</ProtectedRoute>
```

---

## 5. Facade (Façade)
- **Référence** : `https://refactoring.guru/fr/design-patterns/facade`
- **Intention** : Fournir une interface unifiée et simple vers un ensemble complexe de modules, hooks ou APIs.
- **Problème résolu** : Sans façade, un composant UI devrait orchestrer lui-même Redux, RBAC, `useScoped`, `readable`, `URLSearchParams`, i18n et les erreurs.
- **Exemple TypeScript / React** :
```ts
// Le hook de fonctionnalité est la Façade idiomatique en React (voir skill frontend-feature-hooks) :
export const useProductOverview = (productId?: string) => {
  const { canRead } = useProductAccess();
  const query = useGetProductOverviewQuery(useScoped({ productId: productId ?? "" }, canRead && !!productId));
  return { overview: readable(query), isError: query.isError, retry: query.refetch };
};
```
- **Piège** : Laisser la Façade devenir un *God Hook* couplé à tout le module (→ découper en sous-hooks).

---

## 6. Flyweight (Poids-mouche)
- **Référence** : `https://refactoring.guru/fr/design-patterns/flyweight`
- **Intention** : Optimiser la mémoire en partageant l'état intrinsèque immuable commun entre de nombreux objets similaires.
- **Problème résolu** : Rendu de milliers de cellules/badges répétant les mêmes métadonnées statiques (couleurs, icônes, configurations de thèmes).
- **Exemple TypeScript / Frontend** :
```ts
const STATUS_CONFIG: Record<OrderStatus, { className: string; icon: LucideIcon }> = {
  PAID: { className: "bg-emerald-50 text-emerald-700", icon: CheckCircle2 },
  OVERDUE: { className: "bg-rose-50 text-rose-700", icon: AlertCircle },
};
```

---

## 7. Proxy (Procuration)
- **Référence** : `https://refactoring.guru/fr/design-patterns/proxy`
- **Intention** : Fournir un substitut ou un intermédiaire contrôlant l'accès à un autre objet (cache, contrôle d'accès, chargement paresseux, journalisation).
- **Variantes** : *Protection Proxy* (`ProtectedRoute`, `<Module>RouteGate`), *Caching Proxy* (`api` RTK Query devant le gateway), *Virtual Proxy* (`React.lazy` pour le code-splitting).
- **Exemple TypeScript / Frontend** :
```ts
class CachedReferenceGateway implements ReferenceGateway {
  private cache = new Map<string, Promise<Category[]>>();
  constructor(private readonly inner: ReferenceGateway) {}

  getCategories(tenantId: string): Promise<Category[]> {
    if (!this.cache.has(tenantId)) {
      this.cache.set(tenantId, this.inner.getCategories(tenantId));
    }
    return this.cache.get(tenantId)!;
  }
}
```
