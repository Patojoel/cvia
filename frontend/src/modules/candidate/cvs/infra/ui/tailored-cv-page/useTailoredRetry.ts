import { useRef, useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { defaultCvLanguage } from "@/modules/candidate/documents/models/CvLayout";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { useApplyResume } from "../../../../applications/infra/ui/components/useApplyResume";
import { candidatePaths } from "../../../../routes/candidateRoutes";
import { aiRequestCost, tailoredRetryRequest } from "../../../models/aiRetry";
import type { TailoredCv } from "../../../models/TailoredCv";
import { requestCvTranslationAsync } from "../../../usecases/request-cv-translation/RequestCvTranslationAsync";
import { requestTailoredCvAsync } from "../../../usecases/request-tailored-cv/RequestTailoredCvAsync";
import { aiRequestStorage } from "../../storage/aiRequestStorage";
import { cvsErrorMessage } from "../cvsErrorMessage";

/**
 * Un CV adapté ou une traduction en échec (crédits rendus) se redemande d'ici :
 * une nouvelle demande, puis son écran. L'id et la clé restent les mêmes tant
 * qu'elle n'a pas abouti : un double envoi ne débite qu'une fois.
 */
export function useTailoredRetry(
  tailoredCvId: string,
  cv: TailoredCv | undefined,
) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const resume = useApplyResume();
  const { formatMessage, language } = useI18n();

  // 3. État local (l'écran repart à neuf d'un CV à l'autre)
  const [kept] = useState(() => aiRequestStorage.read(tailoredCvId));
  const ids = useRef<{ id: string; idempotencyKey: string } | null>(null);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const request =
    cv?.status === "failed"
      ? tailoredRetryRequest(cv, kept, defaultCvLanguage(language))
      : null;

  // 5. Actions
  const run = async () => {
    if (!request) return;
    ids.current ??= { id: generateUuid(), idempotencyKey: generateUuid() };
    const { id, idempotencyKey } = ids.current;
    aiRequestStorage.remember(id, request);
    setSending(true);
    setError(null);
    const result =
      request.kind === "translation"
        ? await dispatch(
            requestCvTranslationAsync({
              translationId: id,
              sourceCvId: request.sourceCvId,
              language: request.language,
              idempotencyKey,
            }),
          )
        : await dispatch(
            requestTailoredCvAsync({
              tailoredCvId: id,
              offerId: request.offerId,
              language: request.language,
              letterTone: request.letterTone,
              idempotencyKey,
            }),
          );
    setSending(false);
    if (
      requestCvTranslationAsync.fulfilled.match(result) ||
      requestTailoredCvAsync.fulfilled.match(result)
    ) {
      ids.current = null;
      void navigate(
        resume.keep(candidatePaths.tailoredCv(result.payload.tailoredCvId)),
        { replace: true },
      );
    } else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    /** `null` : rien à redemander d'ici. */
    action: request
      ? { cost: aiRequestCost(request), sending, run: () => void run() }
      : null,
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
  };
}

export type TailoredRetryBehavior = ReturnType<typeof useTailoredRetry>;
