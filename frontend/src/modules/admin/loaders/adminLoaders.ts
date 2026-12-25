import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { authApi } from "@/modules/auth/infra/api/authApi";

/** Précharge une lecture d'administration, seulement pour un compte admin. */
export const createAdminLoader =
  (store: AppStore, prefetch: () => void): LoaderFunction =>
  async () => {
    const request = store.dispatch(authApi.endpoints.getMe.initiate());
    try {
      if ((await request.unwrap()).isAdmin) prefetch();
    } catch {
      // Hors ligne ou session perdue : l'écran dira ce qui manque.
    } finally {
      request.unsubscribe();
    }
    return null;
  };
