import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { jobSearchesApi } from "../api/jobSearchesApi";

/** La recherche, lue dès l'ouverture. */
export const createJobSearchLoader =
  (store: AppStore): LoaderFunction =>
  ({ params }) => {
    if (params.searchId)
      store.dispatch(
        jobSearchesApi.util.prefetch("getMyJobSearch", params.searchId, {
          force: true,
        }),
      );
    return null;
  };
