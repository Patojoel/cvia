import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { creditsApi } from "@/modules/candidate/credits/infra/api/creditsApi";
import { cvsApi } from "@/modules/candidate/cvs/infra/api/cvsApi";

import { documentsApi } from "../api/documentsApi";

/** Format, modèle, téléchargement : le choix mémorisé, la photo et le CV global (nom du fichier). */
export const createLayoutLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(documentsApi.util.prefetch("getMyCvLayout", undefined, {}));
    store.dispatch(documentsApi.util.prefetch("getMyCvPhoto", undefined, {}));
    store.dispatch(cvsApi.util.prefetch("getMyGlobalCv", undefined, {}));
    return null;
  };

/** Photo et retouche : l'état de la photo et le solde (coût affiché avant le clic). */
export const createPhotoLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(
      documentsApi.util.prefetch("getMyCvPhoto", undefined, { force: true }),
    );
    store.dispatch(creditsApi.util.prefetch("getMyCredits", undefined, {}));
    return null;
  };
