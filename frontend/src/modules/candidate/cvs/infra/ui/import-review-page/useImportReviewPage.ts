import { useState } from "react";
import { useNavigate, useParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  resumeCreationStep,
  withKnownIdentity,
} from "../../../models/firstCvFlow";
import { saveCvDraftAsync } from "../../../usecases/save-cv-draft/SaveCvDraftAsync";
import { useGetMyCvDraftQuery, useGetMyCvImportQuery } from "../../api/cvsApi";
import { cvsErrorMessage } from "../cvsErrorMessage";

/**
 * UC-034, UC-038 R2 et R10 : ce que l'import a lu, avec l'identité déjà donnée,
 * puis les mêmes étapes que la création, déjà remplies, à vérifier.
 */
export function useImportReviewPage() {
  // 1. Paramètres et outils
  const { importId = "" } = useParams();
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const importQuery = useGetMyCvImportQuery(importId);
  const draftQuery = useGetMyCvDraftQuery();

  // 3. État local
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const read = importQuery.data?.document;
  const known = draftQuery.data?.document.identity;
  const document = read && known ? withKnownIdentity(read, known) : undefined;

  // 5. Actions
  const check = async () => {
    if (!document) return;
    setPending(true);
    setError(null);
    const result = await dispatch(
      saveCvDraftAsync({ document, step: resumeCreationStep("", document) }),
    );
    setPending(false);
    if (saveCvDraftAsync.fulfilled.match(result))
      void navigate(candidatePaths.cvGuidedCheck, { replace: true });
    else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    isError: importQuery.isError || draftQuery.isError,
    loadError: importQuery.error ?? draftQuery.error,
    isRetrying: importQuery.isFetching || draftQuery.isFetching,
    retry: () => {
      void importQuery.refetch();
      void draftQuery.refetch();
    },
    document,
    pending,
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    check: () => void check(),
    retryAction: error && canRetry(error) ? () => void check() : undefined,
  };
}

export type ImportReviewPageBehavior = ReturnType<typeof useImportReviewPage>;
