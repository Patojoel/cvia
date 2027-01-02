import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { authApi } from "@/modules/auth/infra/api/authApi";

/** Précharge une lecture d'administration, seulement pour un compte admin. */
export const createAdminLoader =
  (
    store: AppStore,
    prefetch: (params: URLSearchParams) => void,
  ): LoaderFunction =>
  async ({ request: route }) => {
    const request = store.dispatch(authApi.endpoints.getMe.initiate());
    try {
      if ((await request.unwrap()).isAdmin)
        prefetch(new URL(route.url).searchParams);
    } catch {
      // Hors ligne ou session perdue : l'écran dira ce qui manque.
    } finally {
      request.unsubscribe();
    }
    return null;
  };
