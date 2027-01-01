import { useRef, useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import type { RequestJobSearchCommand } from "../../../usecases/request-job-search/RequestJobSearchCommand";
import { requestJobSearchAsync } from "../../../usecases/request-job-search/RequestJobSearchAsync";
import { jobSearchesApi } from "../../api/jobSearchesApi";

export type JobSearchRequest = Omit<
  RequestJobSearchCommand,
  "searchId" | "idempotencyKey"
>;

/**
 * Lancer une recherche puis l'ouvrir. L'id et la clé restent les mêmes tant que
 * la même demande n'a pas abouti : un double envoi ne débite qu'une fois.
 */
export function useRequestJobSearch() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const attempt = useRef<{
    signature: string;
    searchId: string;
    idempotencyKey: string;
  } | null>(null);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  const request = async (wanted: JobSearchRequest) => {
    const signature = JSON.stringify(wanted);
    if (attempt.current?.signature !== signature)
      attempt.current = {
        signature,
        searchId: generateUuid(),
        idempotencyKey: generateUuid(),
      };
    const { searchId, idempotencyKey } = attempt.current;
    setSending(true);
    setError(null);
    const result = await dispatch(
      requestJobSearchAsync({ ...wanted, searchId, idempotencyKey }),
    );
    setSending(false);
    if (requestJobSearchAsync.fulfilled.match(result)) {
      attempt.current = null;
      const { search, isReused } = result.payload;
      // UC-121 R5 : les offres sont déjà là, l'écran suivant les montre aussitôt.
      await dispatch(
        jobSearchesApi.util.upsertQueryData(
          "getMyJobSearch",
          search.id,
          search,
        ),
      );
      void navigate(candidatePaths.jobSearch(search.id), {
        state: isReused ? { reused: true } : null,
      });
    } else setError(result.payload ?? { kind: "unknown" });
  };

  return { request, sending, error };
}
