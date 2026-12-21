import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { creditsApi } from "../api/creditsApi";

/** Précharge le solde ; l'écran le lit ensuite avec `useGetMyCreditsQuery`. */
export const createGetMyCreditsLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(creditsApi.util.prefetch("getMyCredits", undefined, {}));

    return null;
  };
