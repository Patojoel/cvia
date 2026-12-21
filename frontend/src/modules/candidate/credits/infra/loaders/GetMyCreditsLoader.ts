import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { creditsApi } from "../api/creditsApi";

/** Précharge le solde et les packs ; l'écran les lit ensuite avec leurs hooks. */
export const createGetMyCreditsLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(creditsApi.util.prefetch("getMyCredits", undefined, {}));
    store.dispatch(creditsApi.util.prefetch("getMyCreditPacks", undefined, {}));

    return null;
  };
