import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { statusApi } from "../api/statusApi";

/** Précharge l'état du service ; l'écran le lit ensuite avec `useGetApiStatusQuery`. */
export const createGetApiStatusLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(statusApi.util.prefetch("getApiStatus", undefined, {}));

    return null;
  };
