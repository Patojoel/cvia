import { useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { toast } from "@/components/ui/toast";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useCvPaperSettings } from "@/modules/candidate/documents/infra/ui/components/useCvPaperSettings";
import { documentsErrorMessage } from "@/modules/candidate/documents/infra/ui/documentsErrorMessage";
import {
  releaseFile,
  saveFile,
} from "@/modules/candidate/documents/infra/ui/saveFile";
import { cvFileName } from "@/modules/candidate/documents/models/CvLayout";
import { downloadCvDocumentAsync } from "@/modules/candidate/documents/usecases/download-cv-document/DownloadCvDocumentAsync";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { firstNameOf } from "../../../models/firstCvFlow";
import { useGetMyGlobalCvQuery } from "../../api/cvsApi";

/** Le temps de lire le message à l'accueil, sans se presser. */
const DOWNLOADED_NOTICE_MS = 8_000;

/**
 * UC-038 : le CV est prêt : le voir, le télécharger, puis l'adapter à une offre.
 * Une fois le fichier sur l'appareil, le parcours est fini : on passe à l'accueil.
 */
export function useCvReadyPage() {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();
  const [params] = useSearchParams();
  const offerId = params.get("offer");

  // 2. Lectures
  const query = useGetMyGlobalCvQuery();
  const paper = useCvPaperSettings();

  // 3. État local
  const [isDownloading, setIsDownloading] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const offerHref = offerId
    ? candidatePaths.offer(offerId)
    : candidatePaths.newOffer;

  // 5. Actions
  /** L'accueil dit où est le fichier ; venu d'une offre, il permet d'y revenir. */
  const finish = () => {
    toast.add({
      type: "success",
      title: formatMessage({ id: "firstCv.ready.downloaded" }),
      timeout: DOWNLOADED_NOTICE_MS,
      actionProps: offerId
        ? {
            children: formatMessage({ id: "firstCv.ready.backToOffer" }),
            onClick: () => void navigate(offerHref),
          }
        : undefined,
    });
    void navigate(candidatePaths.home, { replace: true });
  };

  const download = async () => {
    if (!paper.options || !query.data) return;
    setIsDownloading(true);
    setError(null);
    const result = await dispatch(
      downloadCvDocumentAsync({ kind: "pdf", ...paper.options }),
    );
    setIsDownloading(false);
    if (downloadCvDocumentAsync.fulfilled.match(result)) {
      const { fullName } = query.data.document.identity;
      saveFile(result.payload.url, cvFileName(fullName, "pdf"));
      releaseFile(result.payload.url);
      finish();
    } else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    isError: query.isError,
    loadError: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    document: query.data?.document,
    firstName: query.data ? firstNameOf(query.data.document) : "",
    /** Venu d'une offre : on y retourne ; sinon, on en ajoute une. */
    hasOffer: offerId !== null,
    offerHref,
    canDownload: !!paper.options && !isDownloading,
    isDownloading,
    errorMessage: error ? documentsErrorMessage(error, formatMessage) : null,
    download: () => void download(),
    retryAction: error && canRetry(error) ? () => void download() : undefined,
  };
}

export type CvReadyPageBehavior = ReturnType<typeof useCvReadyPage>;
