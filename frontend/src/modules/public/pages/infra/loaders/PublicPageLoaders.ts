import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { publicPagesApi } from "../api/publicPagesApi";

/** Précharge la page sans retarder son affichage. Aucune session n'est lue. */
export const createPublicPageLoader =
  (store: AppStore): LoaderFunction =>
  ({ params }) => {
    if (params.token)
      store.dispatch(
        publicPagesApi.util.prefetch("getPublicPage", params.token, {
          force: false,
        }),
      );
    return null;
  };
