# Patrons de Création (Creational Patterns) — Refactoring.Guru

Source : [https://refactoring.guru/fr/design-patterns/creational-patterns](https://refactoring.guru/fr/design-patterns/creational-patterns)

---

## 1. Factory Method (Fabrique)
- **Référence** : `https://refactoring.guru/fr/design-patterns/factory-method`
- **Intention** : Définir une interface pour créer un objet, mais laisser une fabrique ou des sous-classes décider quelle implémentation instancier.
- **Problème résolu** : Le code métier appelle `new ConcreteClass()` partout ; ajouter une variante oblige à modifier tous les appelants (violation OCP/DIP).
- **Exemple TypeScript / Frontend** :
```ts
export interface ExportRenderer {
  render(rows: readonly Record<string, string>[]): Blob;
}

export function createExportRenderer(format: "pdf" | "csv"): ExportRenderer {
  if (format === "pdf") return new PdfExportRenderer();
  return new CsvExportRenderer();
}
```
- **Usages typiques** : `<Entity>Factory.fromApi()`, `createStore()`, `createTestStore()`.
- **Piège** : Créer une hiérarchie de fabriques pour un unique type concret qui ne variera jamais.

---

## 2. Abstract Factory (Fabrique abstraite)
- **Référence** : `https://refactoring.guru/fr/design-patterns/abstract-factory`
- **Intention** : Produire des **familles d'objets liés ou dépendants** sans spécifier leurs classes concrètes.
- **Problème résolu** : Garantir la cohérence entre plusieurs objets créés ensemble (ex. tous les gateways de production HTTP vs tous les fakes InMemory en test).
- **Exemple TypeScript / Frontend** :
```ts
export interface GatewaySuiteFactory {
  createProductGateway(): ProductGateway;
  createOrderGateway(): OrderGateway;
}

export const httpGatewayFactory: GatewaySuiteFactory = {
  createProductGateway: () => new HttpProductReadGateway(),
  createOrderGateway: () => new HttpOrderWriteGateway(),
};
```
- **Piège** : Rigidité si on ajoute fréquemment de nouveaux produits à l'interface de la fabrique.

---

## 3. Builder (Monteur)
- **Référence** : `https://refactoring.guru/fr/design-patterns/builder`
- **Intention** : Construire des objets complexes étape par étape, en permettant de produire différentes configurations avec le même code de construction.
- **Problème résolu** : Constructeurs télescopiques à 8+ paramètres optionnels (`new Report(a, b, undefined, undefined, true, ...)`).
- **Exemple TypeScript / Frontend** :
```ts
export class ProductBuilder {
  private entity: ProductEntity = {
    id: "prod-1",
    name: "Clavier",
    sku: "KB-001",
    categoryId: "cat-1",
    categoryName: "Accessoires",
    status: "ACTIVE",
    stockQuantity: 10,
  };

  withId(id: string) { this.entity = { ...this.entity, id }; return this; }
  withName(name: string) { this.entity = { ...this.entity, name }; return this; }
  withStock(stockQuantity: number) { this.entity = { ...this.entity, stockQuantity }; return this; }
  build(): ProductEntity { return { ...this.entity }; }
}
```
- **Alternative simple en TS** : Pour un objet plat sans logique de construction multi-étapes, une fonction `makeProduct(overrides?: Partial<ProductEntity>)` suffit souvent.

---

## 4. Prototype
- **Référence** : `https://refactoring.guru/fr/design-patterns/prototype`
- **Intention** : Copier des objets existants sans coupler le code à leurs classes concrètes.
- **Problème résolu** : Dupliquer un modèle complexe (template de workflow, grille tarifaire, planning) avec son état imbriqué sans tout reconstruire manuellement.
- **Exemple TypeScript / Frontend** :
```ts
export const clonePricingTemplate = (
  source: PricingTemplate,
  nextName: string,
): PricingTemplate => ({
  ...structuredClone(source),
  id: crypto.randomUUID(),
  name: nextName,
});
```
- **Piège** : Attention aux copies superficielles (`{ ...obj }`) qui partagent les tableaux/objets imbriqués.

---

## 5. Singleton
- **Référence** : `https://refactoring.guru/fr/design-patterns/singleton`
- **Intention** : Garantir qu'une classe ne possède qu'une seule instance et fournir un point d'accès global contrôlé.
- **Problème résolu** : Partage d'une ressource unique à l'échelle de l'application (connexion WebSocket, registre `api`, store principal).
- **Exemple TypeScript / Frontend** :
```ts
// En ESM (TypeScript/Vite), un module exportant une instance unique joue naturellement ce rôle :
class RealtimeBus {
  private handlers = new Map<string, Set<(payload: unknown) => void>>();
  on(type: string, fn: (payload: unknown) => void) { /* ... */ }
}
export const realtimeBus = new RealtimeBus();
```
- **Piège majeur** : État global caché qui rend les tests interdépendants et viole DIP. **Toujours préférer l'injection de dépendances** (comme `extraArgument` dans Redux) plutôt qu'un Singleton importé partout.
