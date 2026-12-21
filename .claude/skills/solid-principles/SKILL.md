---
name: solid-principles
description: >-
  Guide pratique et générique des 5 principes SOLID (SRP, OCP, LSP, ISP, DIP) appliqués au
  développement frontend moderne (TypeScript strict, React 19, Redux Toolkit, RTK Query,
  architecture hexagonale). À charger dans tout projet lors de la conception de composants, hooks,
  gateways, slices ou services, ou lors d'une revue d'architecture et d'un refactoring pour détecter
  les couplages et violations.
---

> **CV IA** : skill générique, adapté de vossou. Ses exemples (RBAC, `useScoped`, multi-tenant) peuvent ne pas exister ici ; les noms, chemins et règles de CV IA sont ceux du skill `frontend-stack`, qui prime.

# Principes SOLID — Application Frontend (TypeScript / React / Hexagonal)

Les 5 principes **SOLID** (Robert C. Martin) sont des **boussoles de conception et des détecteurs de couplage**, pas des cérémonies bureaucratiques. L'objectif est un code **facile à comprendre, tester et faire évoluer**.

---

## 1. S — Single Responsibility Principle (Responsabilité unique)

> *Un module, un composant, un hook ou une fonction ne doit avoir qu'**une seule raison de changer** (un seul axe de changement).*

### Symptômes de violation en frontend
- Un composant `.tsx` qui fait à la fois : l'appel API, le mapping JSON backend, le calcul métier, la vérification RBAC, la gestion d'un formulaire et le rendu de 400 lignes de JSX.
- Un God-Hook qui gère simultanément les filtres URL, la validation de 3 formulaires et l'export PDF.
- Un slice Redux qui stocke à la fois le cache réseau paginé, l'état des modales et des calculs dérivés.

### Application en architecture hexagonale
Chaque couche d'un module porte **une** responsabilité précise :
- `infra/repo/Http*Gateway.ts` → transport HTTP (change si l'API HTTP change).
- `infra/factories/*Factory.ts` → mapping DTO ↔ Entité (change si le schéma JSON backend change).
- `domain/*.ts` → règles métier pures (change si une règle métier change).
- `infra/ui/**/use*.ts` → orchestration d'état de vue (change si le parcours utilisateur change).
- `infra/ui/**/*.tsx` → présentation visuelle (change si la maquette change).

```tsx
// ❌ Violation SRP : composant qui fetch, mappe, calcule et affiche
function RevenueCard({ accountId }: { accountId: string }) {
  const [avg, setAvg] = useState(0);
  useEffect(() => {
    fetch(`/api/accounts/${accountId}`).then((r) => r.json()).then((d) => setAvg(d.sum / d.count));
  }, [accountId]);
  return <div>{avg.toFixed(2)}</div>;
}

// ✅ Respect SRP : calcul en domain/, lecture via hook de fonctionnalité, rendu pur dans le composant
function RevenueCard({ averageLabel }: { averageLabel: string }) {
  return <div className="text-lg font-semibold">{averageLabel}</div>;
}
```

---

## 2. O — Open/Closed Principle (Ouvert à l'extension, fermé à la modification)

> *Une entité logicielle doit être **ouverte à l'extension** (ajouter un nouveau comportement) et **fermée à la modification** (sans altérer le code stable existant).*

### Symptômes de violation en frontend
- Un `switch (role)` ou `if (exportType === ...)` recopié dans 5 fichiers : chaque nouveau cas oblige à modifier tous ces fichiers.
- Un composant générique (`CreationDialog`, `DataTable`) modifié en interne à chaque écran via de nouveaux flags booléens (`isOrdersPage`, `hideFooterIfAdmin`).

### Application en React / TypeScript
- **Composition React** (`children`, slots `header` / `footer` / `actions`) plutôt que des flags booléens internes.
- **Registres / Stratégies** (`Record<Kind, Strategy>`) ou **listeners** (`startAppListening`) pour greffer de nouveaux comportements sans toucher l'émetteur.
- **RTK Query `injectEndpoints`** : chaque module étend `api` sans modifier `app/store/api.ts`.

```tsx
// ❌ Violation OCP : la modale doit être modifiée pour chaque nouveau cas métier
function ConfirmDialog({ isDeleteOrder, isArchiveProduct }: Props) { /* if/else partout */ }

// ✅ Respect OCP : ouverte par composition et props génériques
function ConfirmDialog({ title, description, confirmLabel, tone = "danger", onConfirm }: Props) {
  /* stable quel que soit le cas métier */
}
```

> **Garde-fou** : ne pas créer une couche d'extension abstraite avant d'avoir une variation réelle (un simple `switch` sur une enum fermée à 2 cas qui ne bouge pas suffit).

---

## 3. L — Liskov Substitution Principle (Substitution de Liskov)

> *Toute implémentation d'une interface ou sous-classe doit pouvoir **remplacer son contrat parent** sans surprendre l'appelant ni casser ses invariants.*

### Symptômes de violation en frontend
- Un `Fake<Module>Gateway` utilisé dans les tests qui ignore des paramètres de filtrage, retourne un format différent du `Http*Gateway`, ou jette `throw new Error("Not implemented")`.
- Un composant wrapper `CustomButton` qui accepte `ButtonProps` mais avale `onClick`, `disabled`, `ref` ou `aria-*` sans les transmettre au `<button>` natif.

### Application
- `HttpProductReadGateway` et `FakeProductReadGateway` respectent **exactement** le même contrat `ProductGateway` (types, erreurs levées comme `ForbiddenException`, effets observables).
- Les composants de `components/ui/` propagent systématiquement `...props`, fusionnent `className` avec `cn(...)` et préservent les comportements ARIA/clavier natifs et Radix.

```tsx
// ❌ Violation LSP : casse les attentes d'un bouton HTML standard (disabled/aria/type perdus)
function PrimaryButton({ label, onClick }: { label: string; onClick: () => void }) {
  return <div onClick={onClick}>{label}</div>;
}

// ✅ Respect LSP : substituable à un vrai <button> accessible
function PrimaryButton({ className, type = "button", ...props }: React.ComponentProps<"button">) {
  return <button type={type} className={cn("...", className)} {...props} />;
}
```

---

## 4. I — Interface Segregation Principle (Ségrégation des interfaces)

> *Aucun client ne doit être forcé de dépendre de méthodes, de valeurs ou de props qu'il n'utilise pas.*

### Symptômes de violation en frontend
- Un gateway monolithique de 40 méthodes : chaque test doit implémenter 39 méthodes factices pour tester un seul cas d'usage.
- Un composant `UserAvatar` qui exige en prop l'objet complet `UserEntity` (30 champs) alors qu'il n'affiche que `fullName` et `avatarUrl`.
- Un God-Hook `useEverything()` qui retourne 25 valeurs et provoque des re-rendus sur tous les consommateurs dès qu'une seule valeur change.

### Application en React / TypeScript
- **Props minimales** : typer exactement ce dont le composant a besoin (`Pick<UserEntity, "fullName" | "avatarUrl">` ou type dédié).
- **Gateways et sous-hooks focalisés** : ex. `useProductOverview(id)` séparé de `useProductFilters(...)` ; ports découpés par sous-domaine cohérent.

```ts
// ❌ Violation ISP : couple l'avatar à toute l'entité UserEntity
type AvatarProps = { user: UserEntity };

// ✅ Respect ISP : interface minimale, réutilisable partout
type AvatarProps = { fullName: string; avatarUrl?: string | null };
```

---

## 5. D — Dependency Inversion Principle (Inversion des dépendances)

> *Les modules de haut niveau (règles métier, cas d'usage, hooks, UI) ne doivent **pas dépendre** des modules de bas niveau (HTTP, `fetch`, `localStorage`, libs concrètes). Les deux doivent dépendre d'**abstractions** (ports/interfaces).*

### Symptômes de violation en frontend
- Importer `new HttpProductReadGateway()` ou appeler `fetch()` directement dans un thunk, un slice, un hook ou un composant React.
- Dépendre directement de `Date.now()` ou `crypto.randomUUID()` dans une règle métier pure sans pouvoir les injecter en test.

### Application (pilier de l'architecture hexagonale)
- **Abstraction (Port)** : `models/gateway/ProductGateway.ts` (détenu par le domaine).
- **Détail (Adapter)** : `infra/repo/HttpProductReadGateway.ts` (implémente `ProductGateway`).
- **Composition Root (DI)** : `modules/<espace>/config/*ExtraArguments.tsdependencies.ts` assemble les implémentations concrètes et les injecte via `thunk: { extraArgument }` dans `createStore()`.
- **Tests** : `createTestStore({ productGateway: new FakeProductReadGateway() })` remplace l'adapter en une ligne, sans `vi.mock`.

```ts
// ❌ Violation DIP : le cas d'usage dépend de l'implémentation HTTP concrète
import { HttpProductReadGateway } from "@/modules/products/infra/repo/HttpProductReadGateway";
const gateway = new HttpProductReadGateway();

// ✅ Respect DIP : le cas d'usage dépend uniquement du port injecté via extra
export const CreateProductAsync = createAppAsyncThunk<CreateProductResponse, CreateProductCommand>(
  "products/create/loading",
  async (command, { extra: { productGateway }, rejectWithValue }) =>
    apiMiddleware({
      apiCall: productGateway.create(command),
      rejectWithValue,
      error: (r) => !r.isCreated,
    }),
);
```

---

## 6. Grille de revue SOLID rapide (avant commit)

| Principe | Question de contrôle |
|---|---|
| **SRP** | Chaque fichier/composant/hook a-t-il une seule raison claire de changer ? |
| **OCP** | Puis-je ajouter un nouveau cas/variante par composition ou enregistrement sans éditer un socle partagé ? |
| **LSP** | Mes fakes in-memory et composants wrappers respectent-ils intégralement le contrat de leur interface/élément natif ? |
| **ISP** | Mes props, hooks et gateways exposent-ils uniquement ce dont leurs appelants ont besoin ? |
| **DIP** | Aucune dépendance concrète (`Http*Gateway`, `fetch`) n'est-elle importée dans les couches métier/application/hooks/UI ? |
