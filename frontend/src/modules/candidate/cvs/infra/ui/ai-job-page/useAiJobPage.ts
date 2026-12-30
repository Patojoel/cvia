import { useEffect } from "react";
import { useNavigate, useParams } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  aiJobDestination,
  aiJobPollingInterval,
  aiJobRetryTarget,
} from "../../../models/AiJob";
import { cvsApi, useGetMyAiJobQuery } from "../../api/cvsApi";
import { failedJobMessage } from "../cvsErrorMessage";

/**
 * L'attente d'une tâche IA (création du CV, lecture d'un import, retouche) : relue toutes
 * les 2 s ; réussie, on va au CV ou à la vérification ; échouée, on dit pourquoi
 * (les crédits sont déjà rendus).
 */
export function useAiJobPage() {
  // 1. Paramètres et outils
  const { jobId = "" } = useParams();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const cached = cvsApi.endpoints.getMyAiJob.useQueryState(jobId);
  const query = useGetMyAiJobQuery(jobId, {
    pollingInterval: aiJobPollingInterval(cached.data),
    refetchOnMountOrArgChange: true,
  });
  const job = query.isError ? undefined : query.data;

  // 5. Effet : la tâche réussie mène à son résultat.
  const destination = aiJobDestination(job);
  useEffect(() => {
    if (!destination) return;
    void navigate(
      destination.to === "importReview"
        ? candidatePaths.cvImportReview(destination.importId)
        : destination.to === "photoRetouch"
          ? candidatePaths.cvRetouchResult
          : candidatePaths.globalCv,
      // Le CV global vient d'être créé : l'écran du CV le dit.
      { replace: true, state: { saved: destination.to === "globalCv" } },
    );
  }, [destination, navigate]);

  const target = aiJobRetryTarget(job);

  // 7. Contrat rendu à la vue
  return {
    /** Le fichier ou la photo se redonne sur son écran. */
    retryHref:
      target === "import"
        ? candidatePaths.cvImport
        : target === "retouch"
          ? candidatePaths.cvRetouch
          : null,
    kind: job?.kind,
    isPending: !job || job.status === "pending",
    isFailed: job?.status === "failed",
    failure:
      job?.status === "failed"
        ? failedJobMessage(job.errorCode, formatMessage)
        : null,
    isError: query.isError,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
  };
}

export type AiJobPageBehavior = ReturnType<typeof useAiJobPage>;
