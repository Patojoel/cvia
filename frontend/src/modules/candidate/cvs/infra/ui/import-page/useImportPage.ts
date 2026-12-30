import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { useCreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/useCreditPrice";
import { useWaitingCredits } from "@/modules/candidate/credits/infra/ui/waiting-credits/useWaitingCredits";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  CV_FILE_ACCEPT,
  CV_PHOTO_ACCEPT,
  cvFileProblem,
} from "../../../models/cvFiles";
import {
  balanceAfter,
  canAfford,
  CV_IMPORT_COST,
} from "../../../models/cvCosts";
import { startCvImportAsync } from "../../../usecases/start-cv-import/StartCvImportAsync";
import { cvsErrorMessage } from "../cvsErrorMessage";

/**
 * UC-034 : choisir un ancien CV (ou le photographier), puis lancer sa lecture
 * pour 3 crédits ; une nouvelle clé d'idempotence par fichier choisi.
 */
export function useImportPage() {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage, formatNumber } = useI18n();

  // 2. Lectures
  const creditsQuery = useGetMyCreditsQuery();
  const waiting = useWaitingCredits();
  const price = useCreditPrice()(CV_IMPORT_COST);

  // 3. État local
  const [file, setFile] = useState<File | null>(null);
  const [idempotencyKey, setIdempotencyKey] = useState(generateUuid);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const problem = file ? cvFileProblem(file.size) : null;
  const balance = creditsQuery.data?.balance;

  // 5. Actions
  const start = async () => {
    if (!file || problem) return;
    setError(null);
    setPending(true);
    const result = await dispatch(
      startCvImportAsync({ idempotencyKey, file, fileName: file.name }),
    );
    setPending(false);
    if (startCvImportAsync.fulfilled.match(result)) {
      void navigate(candidatePaths.aiJob(result.payload.jobId), {
        replace: true,
      });
    } else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    photoAccept: CV_PHOTO_ACCEPT,
    fileAccept: CV_FILE_ACCEPT,
    file,
    fileSize: file
      ? formatNumber(Math.max(1, Math.round(file.size / 1024)))
      : "",
    problem,
    choose: (next: File | null) => {
      setFile(next);
      setError(null);
      setIdempotencyKey(generateUuid());
    },
    cost: CV_IMPORT_COST,
    balance,
    /** « 3 crédits offerts », ou « 3 crédits ». */
    price: price.label,
    isGift: price.kind === "offered",
    offeredAfter: balanceAfter(creditsQuery.data?.offered, CV_IMPORT_COST),
    waiting,
    isWaitingForNumber: waiting.count > 0 || waiting.arrival === "arriving",
    canAfford: canAfford(balance, CV_IMPORT_COST),
    pending,
    canStart:
      !!file && !problem && !pending && canAfford(balance, CV_IMPORT_COST),
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    start: () => void start(),
    retryAction: error && canRetry(error) ? () => void start() : undefined,
  };
}

export type ImportPageBehavior = ReturnType<typeof useImportPage>;
