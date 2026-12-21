---
name: refactoring-guru
description: >-
  Méthodologie complète et générique de Refactoring issue de Refactoring.Guru : Code Propre,
  Dette Technique, les 23 Code Smells (5 familles) et les 6 familles de Techniques de Refactoring
  adaptées à TypeScript, React 19 et Redux Toolkit. À charger dans tout projet avant de refactorer,
  nettoyer, simplifier ou auditer la maintenabilité d'un module, d'un hook, d'un composant ou d'une
  logique métier sans changer son comportement.
---

> **CV IA** : skill générique, adapté de vossou. Ses exemples (RBAC, `useScoped`, multi-tenant) peuvent ne pas exister ici ; les noms, chemins et règles de CV IA sont ceux du skill `frontend-stack`, qui prime.

# Refactoring — Méthodologie & Catalogues Refactoring.Guru

Source de référence : [Refactoring.Guru — Refactoring](https://refactoring.guru/fr/refactoring).

> **Définition** : Refactorer consiste à **améliorer la structure interne** du code sans en modifier le **comportement observable**. Toute modification qui change le comportement fonctionnel, le contrat API ou un effet utilisateur n'est pas un refactoring mais une évolution.

---

## 1. Fondations (Code Propre, Dette Technique, Quand refactorer)

### Code Propre (*Clean Code*)
1. **Évident pour autrui** : noms métier explicites, pas de nombres magiques, logique linéaire sans gymnastique mentale.
2. **Sans duplication** : chaque règle vit à un seul endroit (attention : deux morceaux similaires par coïncidence ≠ duplication métier ; attendre la **règle de trois**).
3. **Minimum de pièces mobiles** : moins de code = moins de bugs et moins de surface de maintenance.
4. **Passe tous les tests** : la suite verte est le contrat de sûreté.

### Dette Technique
- Comme un emprunt financier : prendre des raccourcis accélère aujourd'hui mais génère des **intérêts composés** (code smells, ralentissement, régressions) à chaque nouvelle feature.
- Le refactoring rembourse progressivement le principal de cette dette.

### Quand refactorer ?
1. **Règle de trois** : 1re fois → écrire simplement ; 2e fois → tolérer la duplication ; 3e fois → refactorer.
2. **Avant d'ajouter une feature** (*Règle du terrain préparé*) : rendre le changement facile, puis faire le changement facile.
3. **Après la correction d'un bug** : nettoyer la cause structurelle qui a permis le bug.
4. **En revue de code** et selon la **règle du Boy-Scout** : laisser la zone touchée un peu plus propre qu'à l'arrivée, sans sortir du périmètre.

---

## 2. Protocole de Refactoring Sûr (obligatoire)

1. **Vérifier le filet de sécurité** : lancer les tests (`npm run test -- --run`). Si la zone n'est pas couverte, écrire d'abord des **tests de caractérisation** qui figent le comportement actuel.
2. **Un pas atomique à la fois** : appliquer **une seule** technique de refactoring par étape (ex. *Extract Method*, puis *Replace Nested Conditional with Guard Clauses*). Ne jamais mélanger refactoring et nouvelle fonctionnalité.
3. **Vérifier après chaque pas** : relancer les tests ciblés + `tsc` / `npm run lint`. Au moindre rouge, annuler le pas et le découper plus finement.
4. **Commiter proprement** : préfixe `refactor: …` distinct des commits `feat:` ou `fix:`.
5. **Garantir l'invariant** : comportement observable, contrats `Command`/`Response`, cache RTK Query et accessibilité strictement préservés.

---

## 3. Matrice de diagnostic rapide : Smell → Techniques

Consulter les fiches détaillées selon le besoin :
- **Les 23 Code Smells (5 familles)** → [references/code-smells.md](./references/code-smells.md)
- **Les 6 familles de Techniques de Refactoring** → [references/refactoring-techniques.md](./references/refactoring-techniques.md)

| Famille de Smell | Smells principaux | Techniques Refactoring.Guru à appliquer en priorité |
|---|---|---|
| **Bloaters** (Code boursouflé) | Long Method, Large Class / God Component / God Hook, Primitive Obsession, Long Parameter List, Data Clumps | *Extract Method*, *Extract Class / Sub-Hook / Subcomponent*, *Replace Data Value with Object*, *Introduce Parameter Object*, *Preserve Whole Object* |
| **OO Abusers** (Abus OO) | Switch Statements, Temporary Field, Refused Bequest, Alternative Classes with Different Interfaces | *Replace Conditional with Polymorphism / Strategy Map*, *Replace Nested Conditional with Guard Clauses*, *Replace Inheritance with Delegation* |
| **Change Preventers** (Freins au changement) | Divergent Change, Shotgun Surgery, Parallel Inheritance Hierarchies | *Extract Class / Module*, *Move Method / Move Field*, *Inline Class* |
| **Dispensables** (Superflus) | Comments (paraphrase), Duplicate Code, Lazy Class, Data Class, Dead Code, Speculative Generality | *Extract Method*, *Pull Up Method*, *Inline Class*, *Collapse Hierarchy*, *Remove Parameter*, suppression du code mort |
| **Couplers** (Couplage excessif) | Feature Envy, Inappropriate Intimacy, Message Chains, Middle Man, Incomplete Library Class | *Move Method*, *Hide Delegate*, *Remove Middle Man*, *Introduce Local Extension / Adapter* |

---

## 4. Checklist de fin de refactoring

- [ ] Aucun changement de comportement observable (tous les tests existants restent verts sans affaiblir les assertions) ?
- [ ] Pas de nouvelle abstraction spéculative ajoutée au nom du « propre » ?
- [ ] Tests, lint et build TypeScript verts ?
- [ ] Diff minimal, lisible et strictement limité à la zone ciblée ?
