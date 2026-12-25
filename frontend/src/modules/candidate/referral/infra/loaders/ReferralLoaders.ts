import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { referralApi } from "../api/referralApi";

/** Précharge le parrainage sans retarder l'affichage de l'écran. */
export const createReferralLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(
      referralApi.util.prefetch("getMyReferral", undefined, { force: false }),
    );
    return null;
  };
