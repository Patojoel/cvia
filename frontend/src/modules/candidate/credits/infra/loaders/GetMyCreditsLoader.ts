import type { LoaderFunction } from "react-router-dom";

import type { AppStore } from "@/app/store/create-store";
import { readPaging } from "@/shared/utils/pagination";

import { creditsApi } from "../api/creditsApi";

/** Précharge le solde, les packs et la page de l'historique ; l'écran les lit ensuite avec leurs hooks. */
export const createGetMyCreditsLoader =
  (store: AppStore): LoaderFunction =>
  ({ request }) => {
    store.dispatch(creditsApi.util.prefetch("getMyCredits", undefined, {}));
    store.dispatch(creditsApi.util.prefetch("getMyCreditPacks", undefined, {}));
    store.dispatch(
      creditsApi.util.prefetch(
        "listMyCreditEntries",
        readPaging(new URL(request.url).searchParams),
        {},
      ),
    );

    return null;
  };
