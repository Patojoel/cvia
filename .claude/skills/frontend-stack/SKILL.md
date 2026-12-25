---
name: frontend-stack
description: "Idiomes du frontend CV IA (React 19 + Vite + TypeScript strict + Redux Toolkit + RTK Query + Tailwind v4 + shadcn/ui sur Base UI + react-intl) : arborescence d'un module, injection des gateways par extraArgument, lectures RTK Query (gatewayQuery), écritures par thunks (createAppAsyncThunk + apiMiddleware), invalidations du cache, Factory, hooks de fonctionnalité, 4 états, i18n FR/EN, mobile first, tests Vitest avec fakes. À charger avant d'écrire, relire ou refactorer du code dans frontend/src. Prime sur les exemples des skills génériques (design-patterns, refactoring-guru, solid-principles)."
---

# Frontend CV IA : les règles du code

> Sources : `CLAUDE.md` (section Frontend), puis ce skill. Les skills `frontend-feature-hooks` et `frontend-components` détaillent le hook d'écran et les composants. SPA Vite, PWA, **mobile first** : écran de 360 px, Android d'entrée de gamme, 3G.

## 1. Où va chaque fichier

```
src/
  app/        config/ (env, dependencies.ts, extra-argument.ts) · providers/ · router/ · store/ (api, create-app-thunk, create-store, listener, invalidate-when, cache-invalidations)
  infrastructure/http/   HttpProvider (base des gateways : cookies, CSRF X-CvIa-Request, Idempotency-Key, renouvellement de session)
  lib/        i18n/ (config, hooks/useI18n, lang/<module>/<module>-fr.ts et -en.ts) · theme/
  shared/     errors/ (getErrorState → ErrorState) · exceptions/ · utils/ · lib/utils.ts (cn) · hooks/ · test-utils/ · api/openapi.d.ts (GÉNÉRÉ)
  components/ ui/ (shadcn sur Base UI) · feedback/ (Busy…) · illustrations/ · app-shell/
  modules/<espace>/                 auth, candidate, system (puis admin)
    config/<Espace>Dependencies.ts  types des gateways de l'espace
    config/<Espace>ExtraArguments.ts  SEUL endroit qui instancie un Http*Gateway
    routes/                         routes de l'espace (lazy par page, loaders)
    <module>/
      models/                       types d'entités + fonctions pures du métier (sans React ni HTTP)
      gateway/read/  gateway/write/ PORTS : <Module>ReadGateway.ts, <Module>WriteGateway.ts (interfaces)
      usecases/<cas>/               <Cas>Command.ts + <Cas>Response.ts ; + <Cas>Async.ts (thunk) pour une écriture
      slices/                       état client seulement (brouillon, sélection, étape d'un parcours)
      infra/api/                    <module>Api.ts (lectures RTK Query) · <module>CacheInvalidations.ts
      infra/loaders/                préchargement de route (util.prefetch)
      infra/repo/read|write/        Http<Module>ReadGateway.ts, Http<Module>WriteGateway.ts (ADAPTERS, extends HttpProvider)
      infra/repo/api-routes/        URL relatives à VITE_API_BASE_URL
      infra/repo/factory/           <Module>Factory.ts : TOUTES les conversions (fromApi, toApi, toCommand, toFormValues)
      infra/storage/                petites préférences en localStorage (jamais de jeton)
      infra/validators/             <Module>FormSchema.ts (Zod)
      infra/ui/<feature>/           <Feature>View.tsx + use<Feature>.ts + components/
      tests/unit/                   tests Vitest + Fake<Module>Gateway.ts
```

Sens des dépendances : `infra/ui` → `infra/api` | `usecases` → `gateway` | `models`. `models/` ne dépend de rien. Un module n'importe d'un autre module que ses `models/`, ses hooks de lecture (`infra/api`) et ses composants publics, jamais son `infra/repo`.

## 2. Injection de dépendances (règle centrale)

- `AppDependencies` (`app/config/dependencies.ts`) = une clé par espace : `auth`, `candidate`, `system`. `extraArgument` (`app/config/extra-argument.ts`) les assemble.
- Un `Http*Gateway` ne s'importe **que** dans `modules/**/config/*ExtraArgument*.ts`. La règle ESLint `no-restricted-imports` le bloque partout ailleurs.
- Thunks et lectures prennent le gateway dans `extra` ; un test injecte un fake dans le même `extraArgument`.

## 3. Lectures : RTK Query uniquement

```ts
export const creditsApi = api.injectEndpoints({
  endpoints: (build) => ({
    getMyCredits: build.query<GetMyCreditsResponse, void>({
      queryFn: gatewayQuery(({ candidate }, _arg, signal) =>
        candidate.credits.creditsReadGateway.getMyCredits(signal)),
      providesTags: [{ type: "Credits", id: "MINE" }],
    }),
  }),
});
```

- Jamais un thunk ni un slice qui recopie une donnée serveur. Jamais de `fetchBaseQuery`.
- Tout tag se déclare dans `tagTypes` (`app/store/api.ts`) : `{ type, id }`, id `"LIST"` pour une liste.
- Le loader de route précharge (`util.prefetch`) ; l'écran lit avec le hook. Un écran qui doit être frais passe `refetchOnMountOrArgChange` (nombre de secondes, ou `true`).
- Une donnée de référence (pays) : `keepUnusedDataFor` long.
- L'erreur d'une lecture est un `ErrorState` (`kind`, `status`, `code`, `fieldErrors`) ; l'écran affiche `errors.<kind>` ou la traduction du `code`, jamais le message brut.

## 4. Écritures : thunk + invalidation déclarée

```ts
export const addPhoneNumberAsync = createAppAsyncThunk<void, AddPhoneNumberCommand>(
  "auth/addPhoneNumber",
  (command, { extra, rejectWithValue }) =>
    apiMiddleware({ apiCall: extra.auth.authWriteGateway.addPhoneNumber(command), rejectWithValue }),
);

// infra/api/authCacheInvalidations.ts
export const authCacheInvalidations = [
  invalidateWhen(addPhoneNumberAsync, [{ type: "Session", id: "ME" }]),
];
```

- Trio `Command` / `Response` / `Async` dans `usecases/<cas>/` ; `createAppAsyncThunk` + `apiMiddleware`, rien d'autre.
- **Ce qu'une commande change s'invalide dans `infra/api/<module>CacheInvalidations.ts`** (`invalidateWhen(thunk, tags)`, enregistré dans `app/store/cache-invalidations.ts`), jamais par un `refetch()` dans l'écran.
- Affichage immédiat (CV, brouillon) : `fromCreateCommand(command)` mis dans le cache avec `api.util.updateQueryData`, annulé sur `rejected` (modèle `CreateProductAsync` de social-commerce).
- `Idempotency-Key` sur toute requête qui débite des crédits ou crée un paiement (`HttpProvider`).
- Le front génère l'id (UUID v7, `generateUuid`) de ce qu'il crée, **sauf** compte, session, OTP, paiement, mouvement de crédits, tâche IA.

## 5. Contrat d'API

- Types générés : `npm run api:types` (API lancée) → `shared/api/openapi.d.ts`. Jamais réécrits à la main.
- Les `*ApiDto` sont des alias : `type MeApiDto = components["schemas"]["MeReadModel"]`, déclarés dans la Factory.
- La Factory convertit dans les deux sens et absorbe l'inconnu (une valeur d'énumération nouvelle devient `"other"`, jamais une exception).

## 6. Écrans

- Chaque écran ou bloc interactif = `<Feature>View.tsx` (présentation) + `use<Feature>.ts` (comportement), qui exporte `type <Feature>Behavior = ReturnType<typeof use<Feature>>` (skill `frontend-feature-hooks`).
- **Aucune règle métier dans le JSX** : elle vit dans `models/` (fonction pure, testée).
- Hooks partagés à réutiliser : `useCountryName` (`lib/i18n/hooks`, nom de pays par `Intl.DisplayNames`), `useCountdown` (`shared/hooks`, délai de renvoi d'un code). Un ref DOM (focus) reste dans la vue et se passe au hook : un hook ne rend jamais un ref dans son objet (règle `react-hooks/refs`).
- 4 états, toujours (skill `frontend-components`) : 1er chargement par la mascotte (`PageLoader`, `BlockLoader`…) ; relecture `Busy` ; erreur `QueryError` avec « Réessayer » ; vide `Empty` avec l'action suivante.
- Une action principale par écran, en bas (`AppShellActionBar`) ; **coût en crédits sur chaque bouton payant, avant le clic**.
- Tailles tactiles 44 px minimum, champs de 48 px en texte 16 px ; contrastes AA.
- Les informations secondaires se replient (`accordion`), les choix en onglets (`tabs`), les réglages en listes groupées (`list-group`).

## 7. i18n

- Aucun texte visible en dur : `useI18n().formatMessage({ id })`, clés typées. L'anglais a toutes les clés du français, sinon il ne compile pas.
- Pluriels ICU : `{count, plural, one {# crédit} other {# crédits}}`. Dates et nombres par `formatDate` et `formatNumber`, jamais à la main.
- Un refus dit **pourquoi** et **quoi faire** : `auth.errors.<CODE>` traduit le `code` métier.

## 8. Tests (Vitest)

- Fakes écrits à la main (`tests/unit/Fake<Module>Gateway.ts`), jamais de `vi.mock` de module ni d'appel réseau.
- Store de test : `createTestStore({ candidate: { credits: { creditsReadGateway: fake } } })` (`shared/test-utils/createTestStore.ts`) ; les gateways non fournis sont des fakes neutres.
- On teste un **comportement** : une lecture par `endpoint.initiate` puis `select`, en comptant les appels du fake ; un thunk par `dispatch(...).unwrap()` ; une règle pure directement ; une invalidation en vérifiant que la lecture repart.
- Vitest se lance depuis PowerShell (`Set-Location 'C:\Users\HP\Documents\cvia\cvia\frontend'`), lecteur `C:` en majuscule.

## 9. Validation

`npm run check` (lint, tests, build avec `tsc -b`) avant de rendre. Lancer Prettier **seulement** sur les fichiers touchés. Ne jamais annoncer un vert non obtenu, et donner le nombre de tests.

## Checklist

- [ ] Chaque fichier dans sa couche ; aucun `Http*Gateway` hors `config/*ExtraArgument*` ?
- [ ] Lecture par RTK Query + `gatewayQuery` + tag ; écriture par trio + `apiMiddleware` ; invalidation dans `<module>CacheInvalidations.ts` ?
- [ ] Conversions dans la Factory seulement ; DTO = alias de `openapi.d.ts` ?
- [ ] Écran = View + `use<Feature>` + `<Feature>Behavior` ; 4 états ; aucune règle dans le JSX ?
- [ ] Textes FR et EN ; refus traduits par code ; mobile 360 px, 44 px ?
- [ ] Logique testée avec un fake ; `npm run check` vert ?
