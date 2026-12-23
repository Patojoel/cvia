import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { creditsApi } from "@/modules/candidate/credits/infra/api/creditsApi";
import { documentsApi } from "@/modules/candidate/documents/infra/api/documentsApi";

import { cvsApi } from "../api/cvsApi";
import { tailoredCvsApi } from "../api/tailoredCvsApi";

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
    store.dispatch(
      tailoredCvsApi.util.prefetch("listMyTailoredCvs", undefined, {
        force: true,
      }),
    );
    return null;
  };

/** UC-060 : le CV adapté ouvert. */
export const createTailoredCvLoader =
  (store: AppStore): LoaderFunction =>
  ({ params }) => {
    prefetchPaper(store);
    store.dispatch(
      tailoredCvsApi.util.prefetch(
        "getMyTailoredCv",
        params.tailoredCvId ?? "",
        {
          force: true,
        },
      ),
    );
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

/** UC-062 : la lettre du CV adapté (404 tant qu'aucune n'a été demandée) et son CV. */
export const createCoverLetterLoader =
  (store: AppStore): LoaderFunction =>
  ({ params }) => {
    const tailoredCvId = params.tailoredCvId ?? "";
    store.dispatch(
      tailoredCvsApi.util.prefetch("getMyTailoredCv", tailoredCvId, {}),
    );
    store.dispatch(
      tailoredCvsApi.util.prefetch("getMyCoverLetter", tailoredCvId, {
        force: true,
      }),
    );
    return null;
  };
