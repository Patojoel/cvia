# Catalogue des 23 Code Smells — Refactoring.Guru (Adaptation Frontend TS/React)

Source : [https://refactoring.guru/fr/refactoring/smells](https://refactoring.guru/fr/refactoring/smells)

---

## 1. Bloaters (Code boursouflé)
*Code, fonctions, hooks ou composants qui ont grandi jusqu'à devenir difficiles à lire et modifier.*

1. **Long Method** (*Méthode trop longue*)
   - **Symptôme front** : Hook `use*.ts` de 250 lignes ou composant `.tsx` de 500 lignes mélangeant filtres, calculs, modales et JSX.
   - **Remèdes** : *Extract Method*, *Extract Variable*, *Decompose Conditional*, extraction en sous-composants, sous-hooks et fonctions pures dans `domain/`.
2. **Large Class** (*Classe / Composant / Hook obèse*)
   - **Symptôme front** : Un slice ou un écran gère 4 onglets indépendants, 3 modales et l'export PDF dans un seul fichier.
   - **Remèdes** : *Extract Class* / *Extract Subcomponent* / *Extract Hook* par responsabilité.
3. **Primitive Obsession** (*Obsession des types primitifs*)
   - **Symptôme front** : Passer `string` partout pour un statut, un montant, un numéro de téléphone ou un identifiant de portée, avec des validations répétées.
   - **Remèdes** : Unions littérales TS (`"ACTIVE" | "ARCHIVED"`), Value Objects (`shared/vo/`), types dédiés ou schémas Zod.
4. **Long Parameter List** (*Liste de paramètres trop longue*)
   - **Symptôme front** : Fonction à > 4 paramètres positionnels ou composant recevant 18 props à plat.
   - **Remèdes** : *Introduce Parameter Object* (objet typé `Command` ou `Options`), *Preserve Whole Object*, composition React (`children`/slots).
5. **Data Clumps** (*Groupes de données*)
   - **Symptôme front** : `startDate`, `endDate` ou `tenantId`, `periodId`, `userId` toujours passés ensemble dans 6 fonctions.
   - **Remèdes** : Regrouper dans un type cohérent (`DateRange`, `CacheScope`).

---

## 2. Object-Orientation Abusers (Abus de l'orienté objet)
*Applications incomplètes ou maladroites des principes de conception.*

6. **Switch Statements** (*Instructions switch / cascades `if-else`*)
   - **Symptôme front** : Même `switch (status)` dupliqué dans le badge, le tooltip, la couleur et l'action autorisée.
   - **Remèdes** : Map typée `Record<Status, Config>`, *Replace Conditional with Polymorphism* / Strategy.
7. **Temporary Field** (*Champ temporaire*)
   - **Symptôme front** : Propriétés d'état remplies uniquement dans 1 étape sur 4 d'un wizard (`draftError`, `tempStep2Id`).
   - **Remèdes** : Union discriminée (`State` pattern) ou objet dédié à chaque étape.
8. **Refused Bequest** (*Héritage refusé*)
   - **Symptôme front** : Un gateway ou une classe qui hérite d'une classe mère mais jette `"Not implemented"` sur la moitié des méthodes.
   - **Remèdes** : *Replace Inheritance with Delegation*, découpage d'interface (ISP).
9. **Alternative Classes with Different Interfaces** (*Classes alternatives aux interfaces différentes*)
   - **Symptôme front** : Deux gateways ou utilitaires qui font la même chose avec des noms/signatures incompatibles (`fetchAll` vs `getList`).
   - **Remèdes** : *Rename Method*, *Adapter*, unifier sur un contrat commun.

---

## 3. Change Preventers (Freins au changement)
*Modifier une seule exigence impose des modifications en cascade.*

10. **Divergent Change** (*Modifications divergentes*)
    - **Symptôme front** : Modifier le format JSON backend **ou** changer le style d'un tableau oblige à éditer le même fichier.
    - **Remèdes** : Séparer strictement `infra/factories/` (contrat API), `domain/` (règles métier), `infra/ui/**/use*.ts` (orchestration) et `infra/ui/**/*.tsx` (présentation).
11. **Shotgun Surgery** (*Chirurgie au fusil à pompe*)
    - **Symptôme front** : Ajouter un champ à une entité oblige à modifier 15 fichiers éparpillés sans source de vérité.
    - **Remèdes** : *Move Method* / *Move Field*, centraliser dans `models/`, `Factory`, `ApiRoute` et `Schema`.
12. **Parallel Inheritance Hierarchies** (*Hiérarchies d'héritage parallèles*)
    - **Symptôme front** : Chaque nouveau type d'onglet impose de créer manuellement une nouvelle classe dans 3 hiérarchies parallèles.
    - **Remèdes** : Composition + registre déclaratif (configuration par entrée).

---

## 4. Dispensables (Éléments superflus)
*Tout ce dont la suppression rend le code plus clair, plus léger et plus sûr.*

13. **Comments** (*Commentaires palliatifs*)
    - **Symptôme front** : Commentaire qui paraphrase le code ou excuse une fonction illisible ; code commenté laissé « au cas où ».
    - **Remèdes** : *Extract Method* avec un nom explicite, *Rename*, supprimer le code mort (Git le conserve).
14. **Duplicate Code** (*Code dupliqué*)
    - **Symptôme front** : Même logique de vérification RBAC + `useScoped` + pagination copiée dans 4 écrans.
    - **Remèdes** : *Extract Method* / sous-hook partagé / utilitaire commun (dès la 3e occurrence).
15. **Lazy Class** (*Classe / Fichier paresseux*)
    - **Symptôme front** : Fichier wrapper qui ne fait qu'appeler une seule autre fonction sans valeur ajoutée ni couture architecturale.
    - **Remèdes** : *Inline Class* / *Collapse Hierarchy*.
16. **Data Class** (*Classe de données anémique*)
    - **Symptôme front** : Objet manipulé par des dizaines de `if` dispersés dans les composants au lieu de porter ses règles dans `domain/`.
    - **Remèdes** : *Move Method* vers `domain/` (note : DTO/Command/Response restent volontairement des structures de données immuables).
17. **Dead Code** (*Code mort*)
    - **Symptôme front** : Anciens thunks remplacés par RTK Query, props inutilisées, clés i18n orphelines, imports morts.
    - **Remèdes** : Supprimer sans hésiter.
18. **Speculative Generality** (*Généralité spéculative*)
    - **Symptôme front** : Composant `SuperGenericTableV2` avec 25 props optionnelles pour un seul écran réel.
    - **Remèdes** : *Inline*, *Remove Parameter*, YAGNI.

---

## 5. Couplers (Couplage excessif)
*Dépendances trop étroites entre modules ou délégation abusive.*

19. **Feature Envy** (*Envie de fonctionnalité*)
    - **Symptôme front** : Un composant UI fouille dans 5 propriétés internes d'une entité pour calculer un statut métier.
    - **Remèdes** : *Move Method* vers `domain/` ou un sélecteur dédié.
20. **Inappropriate Intimacy** (*Intimité inappropriée*)
    - **Symptôme front** : Module A lit directement l'état interne privé du slice du module B au lieu de passer par son `Selector` ou son API publique.
    - **Remèdes** : Exposer un `Selector` stable ou découpler par événement (`listenerMiddleware`).
21. **Message Chains** (*Chaînes de messages*)
    - **Symptôme front** : `state.workspace.settings.billing.activePlan.limits[0].quota` répété dans tous les composants.
    - **Remèdes** : *Hide Delegate* (exposer un sélecteur `BillingSelector.selectActiveQuota`).
22. **Middle Man** (*Homme du milieu*)
    - **Symptôme front** : Composant ou hook intermédiaire qui ne fait que relayer 10 props sans rien faire d'autre (prop-drilling).
    - **Remèdes** : *Remove Middle Man* — utiliser la composition React (`children`) ou lire directement le hook/sélecteur au bon niveau.
23. **Incomplete Library Class** (*Bibliothèque tierce incomplète*)
    - **Symptôme front** : Une librairie externe (générateur PDF, date picker, client HTTP) ne fournit pas un helper dont l'application a besoin.
    - **Remèdes** : *Introduce Foreign Method* / *Introduce Local Extension* (wrapper dédié dans `shared/` ou `components/ui/`).
