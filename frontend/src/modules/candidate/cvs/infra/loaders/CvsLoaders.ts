import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { creditsApi } from "@/modules/candidate/credits/infra/api/creditsApi";
import { documentsApi } from "@/modules/candidate/documents/infra/api/documentsApi";

import { cvsApi } from "../api/cvsApi";

/** La mise en page et la photo, pour dessiner l'aperçu du CV. */
const prefetchPaper = (store: AppStore) => {
  store.dispatch(documentsApi.util.prefetch("getMyCvLayout", undefined, {}));
  store.dispatch(documentsApi.util.prefetch("getMyCvPhoto", undefined, {}));
};

/** Mes CV : le CV global (ou son absence), son aperçu, et le brouillon pour proposer de reprendre. */
export const createCvsLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(cvsApi.util.prefetch("getMyGlobalCv", undefined, {}));
    store.dispatch(cvsApi.util.prefetch("getMyCvDraft", undefined, {}));
    prefetchPaper(store);
    return null;
  };

/** Mes CV : les CV adaptés partent du CV global, qu'il faut d'abord avoir. */
export const createTailoredCvsLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(cvsApi.util.prefetch("getMyGlobalCv", undefined, {}));
    return null;
  };

/** Modifier le CV : la dernière version enregistrée (celle à renvoyer) et l'aperçu. */
export const createCvEditLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(
      cvsApi.util.prefetch("getMyGlobalCv", undefined, { force: true }),
    );
    prefetchPaper(store);
    return null;
  };

/** Parcours guidé : le brouillon et le solde (coût affiché à la fin). */
export const createGuidedLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(
      cvsApi.util.prefetch("getMyCvDraft", undefined, { force: true }),
    );
    store.dispatch(creditsApi.util.prefetch("getMyCredits", undefined, {}));
    return null;
  };
