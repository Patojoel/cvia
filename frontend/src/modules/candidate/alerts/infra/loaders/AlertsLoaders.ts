import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";

import { alertsApi } from "../api/alertsApi";

/** Précharge les alertes et les réglages sans retarder l'affichage. */
export const createAlertsLoader =
  (store: AppStore): LoaderFunction =>
  () => {
    store.dispatch(
      alertsApi.util.prefetch("getMyJobAlerts", undefined, { force: true }),
    );
    store.dispatch(
      alertsApi.util.prefetch("getMyNotifications", undefined, { force: true }),
    );
    return null;
  };
