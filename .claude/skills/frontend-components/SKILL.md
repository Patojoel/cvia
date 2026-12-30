---
name: frontend-components
description: "Composants et écrans du frontend CV IA (React 19, Tailwind v4, shadcn/ui sur Base UI, lucide-react) : où placer un composant, séparation vue / hook, styles par tokens et cva, 4 états (mascotte, Busy, QueryError, Empty), formulaires react-hook-form + Zod avec les composants Field, aides reliées par aria-describedby, accessibilité, mobile first 360 px, illustrations. À charger avant de créer ou modifier un composant ou un écran. Adapté du skill vossou."
---

# Composants et écrans

## 1. Où placer un composant

Au niveau le plus bas possible ; un composant ne devient commun qu'au **deuxième** usage réel.

| Niveau | Dossier | Exemples |
|---|---|---|
| Primitives (aucun métier) | `components/ui/` | `button`, `field`, `input`, `input-otp`, `select`, `choice-group`, `slider`, `scroll-area`, `pagination`, `sheet`, `tabs`, `accordion`, `list-group`, `skeleton`, `empty`, `query-error`, `spinner` |
| Retour d'état | `components/feedback/` | `Busy` (relecture), états partagés |
| Illustrations | `components/illustrations/` | une par action à comprendre d'un coup d'œil (160 × 120, couleurs du thème, style plat) |
| Coque | `components/app-shell/` | `AppShell`, `AppShellActionBar`, onglets du bas, barre latérale |
| Propre à un module | `modules/<espace>/<module>/infra/ui/<feature>/` | `CreditsView.tsx`, `PhoneNumberSheet.tsx` |

Toujours regarder `components/ui/` avant d'écrire un bouton, un champ, une liste ou un état vide.

## 2. Vue et hook

```
infra/ui/<feature>/
  <Feature>View.tsx      lit use<Feature>(), choisit l'état, assemble
  use<Feature>.ts        comportement (skill frontend-feature-hooks)
  components/            sous-composants de présentation (props minimales)
```

- Props typées et minimales (`type XProps = { … }`), jamais `any`, jamais une entité entière pour deux champs.
- Aucune règle métier ni conversion dans le JSX.
- Au-delà de ~150 lignes ou de plusieurs blocs indépendants : extraire des sous-composants à côté.
- Composition (`children`, emplacements) plutôt qu'une prop qui traverse plus de deux niveaux.

## 3. Styles

- Tokens du thème seulement (`bg-card`, `text-muted-foreground`, `border`, `text-primary`, `bg-destructive`…), jamais de couleur inventée.
- `cn(...)` (`@/shared/lib/utils`) pour fusionner ; `cva` pour les variantes ; une primitive étend `React.ComponentProps<"…">` et propage `...props`.
- Ni pastille de couleur, ni étincelles, ni effet de flou. Icône lucide `size-5` (onglet `size-6`).

## 4. Les 4 états

| Situation | Composant | Règle |
|---|---|---|
| 1er chargement | `PageLoader` (écran), `BlockLoader` (partie), `TaskLoader` (IA), `PaperLoader` (CV) | la mascotte et l'action en mots simples, jamais « Chargement » ; ni `Skeleton` ni `Spinner` |
| Relecture avec données | `<Busy busy={isRefetching}>` | garde les données, `aria-busy` |
| Erreur | `<QueryError error onRetry isRetrying />` | prioritaire sur une ancienne donnée ; dit quoi faire |
| Action ratée | `<ActionError message onRetry isRetrying />` | `onRetry` seulement si `canRetry(error)` ; tâche IA échouée : `PaidRetry` avec son prix |
| Vide (lecture finie) | `Empty` (+ illustration) | dit pourquoi et l'action suivante |
| Bouton, tuile, ligne de liste | `pendingLabel="On enregistre"` | désactivé tout seul : pas de double envoi |

Un état n'est affiché que s'il demande quelque chose à l'utilisateur (ex. le service ne répond pas).

## 5. Formulaires

1. Schéma Zod dans `infra/validators/<Module>FormSchema.ts` ; messages en clés i18n.
2. `useForm` + `zodResolver` dans le hook ; valeurs par défaut par la Factory.
3. Toujours `Field` + `FieldLabel` + `FieldError` (+ `FieldDescription`), `Input`, `InputGroup` (indicatif), `SelectOptions`, `ChoiceGroup`, `Slider`, `InputOTP`. Jamais un `<input>` stylé à la main.
   `FieldLabel`, `FieldDescription` et `FieldError` seulement dans un `Field` (sinon l'écran plante) ; ailleurs `FieldHint`.
4. Champs de 48 px, texte 16 px (pas de zoom sur iPhone).
5. **Aide** : un choix dont l'effet n'est pas évident porte une phrase courte sous le champ, reliée par `aria-describedby`. Un bouton désactivé dit pourquoi.

## 6. Accessibilité et mobile

- HTML sémantique (`section` + titre, `button type="button"`), `aria-label` traduit sur un bouton icône seul, `aria-live="polite"` sur une valeur qui change (solde).
- Zones tactiles de 44 px minimum, focus visible, contrastes AA, textes agrandissables.
- Conçu pour 360 px d'abord ; `min-w-0` + `truncate` dans un flex ; aucun débordement horizontal.
- Action principale dans `AppShellActionBar` ; coût en crédits sur chaque bouton payant.

## Checklist

- [ ] Primitive existante réutilisée ; composant au bon niveau ?
- [ ] Vue sans logique ; hook `use<Feature>` ?
- [ ] 4 états ; aides `aria-describedby` sur les choix non évidents ?
- [ ] Textes FR et EN ; 360 px, 44 px, focus, AA ?
