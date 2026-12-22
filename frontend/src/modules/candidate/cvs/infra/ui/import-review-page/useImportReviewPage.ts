import { useState } from "react";
import { useNavigate, useParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import type { CvDocument } from "../../../models/CvDocument";
import type { CvSection } from "../../../models/CvSections";
import { pointsToCheck } from "../../../models/cvReview";
import { confirmCvImportAsync } from "../../../usecases/confirm-cv-import/ConfirmCvImportAsync";
import { useGetMyCvImportQuery } from "../../api/cvsApi";
import { cvsErrorMessage } from "../cvsErrorMessage";

/** UC-034 (E07) : vérifier et corriger ce qui a été lu, puis l'enregistrer comme CV global (gratuit, R9). */
export function useImportReviewPage() {
  // 1. Paramètres et outils
  const { importId = "" } = useParams();
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const query = useGetMyCvImportQuery(importId);

  // 3. État local : la lecture se copie une fois, puis le candidat la corrige.
  const [document, setDocument] = useState<CvDocument | null>(null);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);
  if (document === null && query.data) setDocument(query.data.document);

  // 4. Valeurs dérivées
  const points = document ? pointsToCheck(document) : [];
  const flagged: CvSection[] = [
    ...new Set(
      points.map((p): CvSection =>
        p.kind === "identity"
          ? "identity"
          : p.kind === "summary"
            ? "summary"
            : "experiences",
      ),
    ),
  ];

  // 5. Actions
  const save = async () => {
    if (!document) return;
    setError(null);
    setPending(true);
    const result = await dispatch(confirmCvImportAsync({ importId, document }));
    setPending(false);
    if (confirmCvImportAsync.fulfilled.match(result))
      void navigate(candidatePaths.globalCv, {
        replace: true,
        state: { saved: true },
      });
    else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading: query.isLoading,
    isError: query.isError,
    loadError: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    document,
    change: setDocument,
    pointsCount: points.length,
    flagged,
    pending,
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    save: () => void save(),
  };
}

export type ImportReviewPageBehavior = ReturnType<typeof useImportReviewPage>;
