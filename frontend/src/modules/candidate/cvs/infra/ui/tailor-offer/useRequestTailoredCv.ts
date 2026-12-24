import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import type { LetterTone } from "../../../models/CoverLetter";
import type { TailorLanguage } from "../../../models/TailoredCv";
import { requestTailoredCvAsync } from "../../../usecases/request-tailored-cv/RequestTailoredCvAsync";

/**
 * UC-060 : lancer l'adaptation puis ouvrir son écran, depuis l'offre ou depuis
 * les questions. L'id et la clé restent les mêmes tant que la demande n'a pas
 * abouti : un double envoi ne débite qu'une fois.
 */
export function useRequestTailoredCv(offerId: string) {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const [ids] = useState(() => ({
    tailoredCvId: generateUuid(),
    idempotencyKey: generateUuid(),
  }));
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  const request = async (
    language: TailorLanguage,
    letterTone: LetterTone | undefined,
  ) => {
    setSending(true);
    setError(null);
    const result = await dispatch(
      requestTailoredCvAsync({ ...ids, offerId, language, letterTone }),
    );
    setSending(false);
    if (requestTailoredCvAsync.fulfilled.match(result))
      void navigate(candidatePaths.tailoredCv(result.payload.tailoredCvId));
    else setError(result.payload ?? { kind: "unknown" });
  };

  return { request, sending, error };
}
