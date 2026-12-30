import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { applicationsApi } from "../api/applicationsApi";

/** Le tableau, relu à chaque arrivée : une tâche a pu finir entre-temps. */
export const createMyOffersLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(
      applicationsApi.util.prefetch("listMyOffers", undefined, {
        force: true,
      }),
    );
    return null;
  };

/** Une candidature, lue dès l'ouverture de son écran. */
export const createApplicationLoader =
  (store: AppStore): LoaderFunction =>
  ({ params }) => {
    if (params.applicationId)
      store.dispatch(
        applicationsApi.util.prefetch(
          "getMyApplication",
          params.applicationId,
          {},
        ),
      );
    return null;
  };
