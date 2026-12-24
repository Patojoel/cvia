import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { applicationsApi } from "../api/applicationsApi";

/** Le suivi, relu à chaque arrivée : une relance peut être due depuis hier. */
export const createApplicationsLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(
      applicationsApi.util.prefetch("listMyApplications", undefined, {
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
