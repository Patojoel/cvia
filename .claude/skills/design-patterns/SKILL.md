---
name: design-patterns
description: >-
  Catalogue complet et générique des 22 Design Patterns (Patrons de conception) issus de
  Refactoring.Guru (Créationnels, Structuraux, Comportementaux) adaptés à TypeScript, React 19,
  Redux Toolkit et à l'architecture hexagonale. À utiliser dans tout projet pour identifier le bon
  patron face à un problème d'architecture récurrent, structurer un module complexe ou évaluer les
  compromis d'un pattern sans tomber dans la sur-ingénierie.
---

> **CV IA** : skill générique, adapté de vossou. Ses exemples (RBAC, `useScoped`, multi-tenant) peuvent ne pas exister ici ; les noms, chemins et règles de CV IA sont ceux du skill `frontend-stack`, qui prime.

# Design Patterns — Catalogue Refactoring.Guru (TypeScript / React)

Source de référence : [Refactoring.Guru — Catalogue des Patrons de Conception](https://refactoring.guru/fr/design-patterns/catalog).

> **Règle d'or anti-overengineering** : un design pattern résout une **force réelle, présente et nommée**. Appliquer un pattern « par anticipation » est un anti-pattern (*Speculative Generality*). Toujours vérifier si une fonction pure, une map typée ou la composition React suffit.

---

## 1. Guide de navigation rapide (les 3 familles, 22 patrons)

Charger uniquement la fiche de référence correspondant à la famille recherchée :

### A. Patrons de création (5) → [references/creational-patterns.md](./references/creational-patterns.md)
*Mécanismes de création d'objets augmentant la flexibilité et la réutilisation.*

| Patron | Intention en 1 phrase | Usage typique Frontend / Architecture Hexagonale |
|---|---|---|
| **Factory Method** | Délègue l'instanciation à une fabrique plutôt qu'au constructeur direct | `<Entity>Factory.fromApi()`, `createStore()`, `createTestStore()` |
| **Abstract Factory** | Crée des familles d'objets compatibles sans coupler leurs classes concrètes | Renderers d'export (PDF vs CSV), suite complète de gateways (HTTP vs InMemory) |
| **Builder** | Construit pas à pas un objet complexe avec différentes représentations | Builders de test (`RootStateBuilder`, `<Entity>Builder`), construction de documents complexes |
| **Prototype** | Clone un objet existant sans dépendre de sa classe concrète | Duplication d'un modèle/template de configuration ou d'un brouillon de planning |
| **Singleton** | Garantit une instance unique avec point d'accès global contrôlé | Service WebSocket, registre `api`, instance `appStore` (à limiter strictement) |

### B. Patrons structurels (7) → [references/structural-patterns.md](./references/structural-patterns.md)
*Assemblage d'objets et de composants en structures plus grandes, souples et efficaces.*

| Patron | Intention en 1 phrase | Usage typique Frontend / Architecture Hexagonale |
|---|---|---|
| **Adapter** | Convertit l'interface d'un composant/API en une interface attendue par le client | `Http*Gateway` (Port ↔ `HttpClient`), `infra/adapters/*ViewModelAdapter` |
| **Bridge** | Sépare une abstraction de son implémentation pour qu'elles varient indépendamment | Rapport générique découplé de son moteur d'export (PDF/CSV/Excel) |
| **Composite** | Traite uniformément les objets individuels et les arborescences | Arbre de menus/permissions RBAC, composants React imbriqués, filtres composites |
| **Decorator** | Ajoute dynamiquement des responsabilités à un objet en l'enveloppant | `gatewayQuery()`, `apiMiddleware()`, `<ProtectedRoute>`, `<Busy>`, middlewares Redux |
| **Facade** | Fournit une interface simplifiée vers un sous-système complexe | Hooks de fonctionnalité (`useListProducts`, `useFileUploader`), `HttpClient` |
| **Flyweight** | Partage l'état intrinsèque immuable pour économiser la mémoire | Registre d'icônes, tokens CSS, maps de config statiques de badges/statuts |
| **Proxy** | Contrôle l'accès à un objet (lazy loading, cache, sécurité, logging) | `api` RTK Query, `React.lazy`, `<Module>RouteGate`, intercepteurs HTTP |

### C. Patrons comportementaux (10) → [references/behavioral-patterns.md](./references/behavioral-patterns.md)
*Algorithmes et répartition efficace des responsabilités et communications entre objets.*

| Patron | Intention en 1 phrase | Usage typique Frontend / Architecture Hexagonale |
|---|---|---|
| **Chain of Responsibility** | Fait passer une requête le long d'une chaîne de gestionnaires | Pipeline de middlewares Redux (`staleContext` → `listener` → `api` → `purgeCache`) |
| **Command** | Encapsule une requête en objet autonome (historique, file, annulation) | Trio CQRS `<CasUsage>Command` + `<CasUsage>Async`, actions Redux |
| **Iterator** | Parcourt une collection sans exposer sa structure interne | Générateurs async TS (`async function*`), pagination par curseur |
| **Mediator** | Centralise les communications entre composants pour réduire leur couplage | `listenerMiddleware`, bus d'événements de modales, `realtimeEvents` |
| **Memento** | Capture et restaure l'état interne d'un objet sans briser l'encapsulation | Historique Annuler/Rétablir dans un éditeur ou brouillon de formulaire |
| **Observer** | Notifie automatiquement des abonnés lors d'un changement d'état | `useSyncExternalStore`, `onRealtimeEvent`, Redux `subscribe` |
| **State** | Modifie le comportement d'un objet lorsque son état interne change | Unions discriminées TS, formulaire multi-étapes (`CreationSteps`), cycle WebSocket |
| **Strategy** | Encapsule une famille d'algorithmes interchangeables à l'exécution | Stratégies de calcul/tarification/tri, exporteurs (PDF / CSV), validateurs par région |
| **Template Method** | Définit le squelette d'un algorithme et laisse les sous-classes préciser des étapes | Classe socle `HttpClient` + gateways, gabarit de `CreationDialog` |
| **Visitor** | Sépare un algorithme de la structure d'objets sur laquelle il opère | Parcours d'arbres de règles, rendu polymorphe de blocs de document |

---

## 2. Comment choisir le bon patron (arbre de décision)

1. **Problème de création complexe ou de couplage au `new`** → *Créationnel* (Factory Method, Abstract Factory, Builder).
2. **Problème d'incompatibilité d'interface ou d'ajout de comportement transverse** → *Structural* (Adapter pour traduire, Decorator pour enrichir, Facade pour simplifier, Proxy pour contrôler l'accès).
3. **Problème de `switch/if` qui explose selon un type ou un statut** → *Strategy* (algorithme choisi de l'extérieur) ou *State* (transitions pilotées par l'état).
4. **Problème de composants qui s'appellent tous mutuellement** → *Mediator* ou *Observer*.
5. **Problème d'action à tracer, retarder ou découpler de son exécution** → *Command*.

## 3. Checklist avant d'introduire un pattern

- [ ] Peux-tu nommer la **force précise** que le pattern résout aujourd'hui (et non « au cas où ») ?
- [ ] Une fonction pure, une map (`Record<K, Fn>`) ou la composition React ne suffit-elle pas ?
- [ ] Le pattern réduit-il réellement le couplage et améliore-t-il la testabilité ?
- [ ] Les noms choisis reflètent-ils le **domaine métier** plutôt que uniquement le jargon GoF ?
