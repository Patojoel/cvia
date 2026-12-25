import { useLocation, useParams } from "react-router-dom";

import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";

import { correctionBlocker } from "../../../models/creditCorrection";
import { useGetSupportAccountQuery } from "../../api/accountsApi";

/** UC-075 : la fiche de support d'un compte, en lecture seule. */
export function useAccountPage() {
  const { userId = "" } = useParams();
  const location = useLocation();
  const { data: me } = useGetMeQuery();
  const query = useGetSupportAccountQuery(userId);
  const sheet = query.isError ? undefined : query.currentData;

  return {
    userId,
    sheet,
    blocker: sheet ? correctionBlocker(sheet, userId, me?.id) : null,
    /** La correction vient d'être enregistrée. */
    justCorrected:
      (location.state as { corrected?: boolean } | null)?.corrected === true,
    isInitialLoading: query.isLoading,
    isRefetching: query.isFetching && sheet !== undefined,
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
  };
}

export type AccountPageBehavior = ReturnType<typeof useAccountPage>;
