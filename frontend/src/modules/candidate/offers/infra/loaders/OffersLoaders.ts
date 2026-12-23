import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { offersApi } from "../api/offersApi";

/** E10 : l'offre, lue dès l'ouverture (le score attend que la fiche soit prête). */
export const createOfferLoader =
  (store: AppStore): LoaderFunction =>
  ({ params }) => {
    if (params.offerId)
      store.dispatch(
        offersApi.util.prefetch("getMyJobOffer", params.offerId, {
          force: true,
        }),
      );
    return null;
  };
