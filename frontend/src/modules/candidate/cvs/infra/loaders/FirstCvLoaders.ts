import {
  redirect,
  type LoaderFunction,
  type ShouldRevalidateFunction,
} from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { authApi } from "@/modules/auth/infra/api/authApi";

import { candidatePaths } from "../../../routes/candidateRoutes";
import { cvsApi } from "../api/cvsApi";
import { cvsLocalStorage } from "../storage/cvsLocalStorage";
import { prefetchPaper } from "./CvsLoaders";
import { identityStatus } from "./identityStatus";

/** Les pages ouvertes à un compte qui n'a pas encore donné son identité. */
const OPEN_PATHS: readonly string[] = [
  candidatePaths.welcome,
  candidatePaths.profile,
];

/**
 * UC-038 R1 : l'identité d'abord. Un compte sans CV global ni identité est
 * mené à la bienvenue ; une fois l'identité connue, on ne revérifie plus.
 */
export const createWelcomeGate =
  (store: AppStore, requireSession: LoaderFunction): LoaderFunction =>
  async (args, context) => {
    const session: unknown = await requireSession(args, context);
    if (session) return session;
    if (OPEN_PATHS.includes(new URL(args.request.url).pathname)) return null;

    const me = authApi.endpoints.getMe.select()(store.getState()).data;
    if (!me || cvsLocalStorage.isIdentityKnown(me.id)) return null;
    const status = await identityStatus(store);
    if (status === "known") cvsLocalStorage.rememberIdentity(me.id);
    return status === "missing" ? redirect(candidatePaths.welcome) : null;
  };

/** Le portier repasse quand on quitte une page ouverte (ex. la bienvenue par le menu). */
export const revalidateWelcomeGate: ShouldRevalidateFunction = ({
  currentUrl,
  nextUrl,
  defaultShouldRevalidate,
}) =>
  defaultShouldRevalidate ||
  (currentUrl.pathname !== nextUrl.pathname &&
    OPEN_PATHS.includes(currentUrl.pathname));

/** Un compte qui a déjà son CV global n'a rien à faire dans le premier CV. */
async function hasGlobalCv(store: AppStore): Promise<boolean> {
  const cv = store.dispatch(cvsApi.endpoints.getMyGlobalCv.initiate());
  try {
    await cv.unwrap();
    return true;
  } catch {
    return false;
  } finally {
    cv.unsubscribe();
  }
}

const prefetchDraft = (store: AppStore) =>
  store.dispatch(
    cvsApi.util.prefetch("getMyCvDraft", undefined, { force: true }),
  );

/** UC-038 : la bienvenue ; avec un CV global, l'accueil. */
export const createWelcomeLoader =
  (store: AppStore): LoaderFunction =>
  async () => {
    prefetchDraft(store);
    prefetchPaper(store);
    return (await hasGlobalCv(store)) ? redirect(candidatePaths.home) : null;
  };

/** UC-038 : la création ; avec un CV global, on le montre. */
export const createFirstCvLoader =
  (store: AppStore): LoaderFunction =>
  async () => {
    prefetchDraft(store);
    prefetchPaper(store);
    return (await hasGlobalCv(store))
      ? redirect(candidatePaths.globalCv)
      : null;
  };

/** UC-034 : ce que l'import a lu, l'identité déjà connue et l'aperçu. */
export const createImportReviewLoader =
  (store: AppStore): LoaderFunction =>
  ({ params }) => {
    store.dispatch(
      cvsApi.util.prefetch("getMyCvImport", params.importId ?? "", {}),
    );
    prefetchDraft(store);
    prefetchPaper(store);
    return null;
  };
