---
name: frontend-feature-hooks
description: "Anatomie d'un hook de fonctionnalité du frontend CV IA (use<Feature>.ts) : façade entre l'écran (JSX déclaratif) et le store (RTK Query, thunks, i18n, router), corps en 7 sections ordonnées, archétypes (orchestrateur, lecture, parcours en étapes, formulaire, action destructive), contrat <Feature>Behavior, erreurs et anti-patterns, tests. À charger avant de créer ou refactorer un écran ou un hook dans infra/ui/. Adapté du skill vossou ; les chemins sont ceux du skill frontend-stack."
---

# Hook de fonctionnalité (`use<Feature>.ts`)

Le hook est la **façade** d'un écran : la vue ne connaît ni Redux, ni RTK Query, ni le router, ni les gateways. Elle reçoit un `<Feature>Behavior` et affiche.

## 1. Ce qu'il fait, ce qu'il ne fait pas

- **Fait** : lire (hooks RTK Query), écrire (`dispatch(xAsync(command)).unwrap()`), traduire les états techniques en états simples (`isInitialLoading`, `isRefetching`, `isError`, `isEmpty`, `isSubmitting`, `canSubmit`), exposer des **intentions** (`retry`, `submit`, `next`, `back`, `requestDelete`, `confirmDelete`).
- **Ne fait pas** : JSX, appel HTTP, règle métier (elle va dans `models/`, fonction pure testée), conversion (elle va dans la Factory).

## 2. Les 7 sections, toujours dans cet ordre

```ts
export function useCredits() {
  // 1. Contexte : dispatch, navigate, useI18n, paramètres d'URL
  // 2. Accès : compte connecté, droits (rôle admin plus tard) ; une lecture ne part pas sans eux (skip)
  // 3. État local : étape d'un parcours, cible d'une confirmation, formulaire (react-hook-form + Zod)
  // 4. Lectures : hooks RTK Query → 4 états
  // 5. Dérivées : useMemo sur des fonctions pures de models/
  // 6. Actions : handlers d'intention (submit, retry, confirm…)
  // 7. Retour : un objet explicite, groupé (data, états, actions)
}

export type CreditsBehavior = ReturnType<typeof useCredits>;
```

L'accès (2) passe avant les lectures (4) : une requête ne part jamais sans le droit (`skip: !canRead`), pour éviter un 401 ou 403 inutile.

## 3. Archétypes : composer plutôt qu'un hook-dieu

Au-delà de ~120 lignes, ou dès qu'un hook mélange lecture, parcours et écriture, on le découpe :

| Archétype | Nom | Responsabilité |
|---|---|---|
| Orchestrateur d'écran | `use<Screen>.ts` | assemble les sous-hooks, expose un seul `Behavior` à la vue |
| Lecture | `use<Entity>.ts` | un endpoint RTK Query → données + 4 états |
| Parcours en étapes | `use<Flow>Flow.ts` | étape courante, `next`/`back`, garde de chaque étape (ex. `useAuthFlow`) |
| Formulaire | `use<Action>Form.ts` | `useForm` + `zodResolver`, valeurs par défaut via la Factory, `submit`, erreurs par champ et globale |
| Action destructive | `useDelete<Entity>.ts` | `target`, `requestDelete`, `cancelDelete`, `confirmDelete`, `isDeleting` ; la confirmation reste ouverte sur erreur |

## 4. Lectures et 4 états

```ts
const query = useGetMyCreditsQuery(undefined, { refetchOnMountOrArgChange: true });
const credits = query.isError ? undefined : query.data;
return {
  credits,
  isInitialLoading: query.isLoading,
  isRefetching: query.isFetching && credits !== undefined,
  isError: query.isError,
  error: query.error,
  isEmpty: credits?.entries.length === 0,
  retry: () => void query.refetch(),
};
```

- **`isError` d'abord** : une erreur n'affiche jamais une ancienne donnée.
- Constantes stables hors du hook (`const NO_ENTRIES: CreditEntry[] = []`).
- Un effet (`useEffect`) ne sert qu'à parler à l'extérieur (minuterie, `localStorage`, focus) ; jamais à recopier un état dérivé, jamais `setState` dans l'effet (règle `react-hooks/set-state-in-effect`).

## 5. Écritures sûres

1. Valeurs par défaut et `Command` construites par la Factory (`toFormValues`, `toXCommand`), jamais à la main dans le hook.
2. Garde avant d'envoyer : règle pure de `models/` + droit ; si bloqué, exposer la raison (clé i18n).
3. `isSubmitting` désactive le bouton (pas de double envoi) ; en édition, `canSubmit` exige `isDirty`.
4. `dispatch(xAsync(command)).unwrap()` ; jamais de gateway direct.
5. Erreur : `fieldErrors` → `form.setError(champ, …)` ; erreur métier → message traduit **dans** le formulaire ou la feuille, qui reste ouverte.
6. **Aucun `refetch()` après succès** : l'invalidation est déclarée dans `<module>CacheInvalidations.ts`.
7. Succès : `reset`, fermeture, `onSuccess?.()`.

## 6. Anti-patterns

| À éviter | Pourquoi | À la place |
|---|---|---|
| `useEffect` qui recopie un état dérivé | double rendu, désynchronisation | calcul direct ou `useMemo` |
| `refetch()` d'une liste après une écriture | couple l'écran au cache, oublie les autres écrans | `invalidateWhen` |
| renvoyer des `setX` bruts | fuit l'implémentation dans la vue | intentions (`requestDelete`…) |
| passer tout le `Behavior` à une feuille | couple la feuille à tout l'écran | props utiles ou `Pick<Behavior, …>` |
| payload `Command` assemblé dans le hook | duplication, difficile à tester | Factory |

## 7. Tests

1. Fonctions pures (`models/`, Factory) : tests Vitest directs.
2. Hook : `renderHook(() => useX(), { wrapper })` avec `createTestStore` et des fakes ; on vérifie états et intentions (ex. `retry` relit).
3. Jamais de `vi.mock`.

## Checklist

- [ ] 7 sections dans l'ordre ; aucune lecture sans accès ?
- [ ] 4 états exposés, `isError` d'abord ?
- [ ] Factory pour valeurs et commandes ; `unwrap()` ; erreurs par champ et globale ; pas de double envoi ; pas de `refetch()` manuel ?
- [ ] `export type <Feature>Behavior = ReturnType<typeof use<Feature>>` ?
- [ ] Logique couverte par un test ?
