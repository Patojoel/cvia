import { useRef, useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { withApplyResume } from "../../../../applications/models/applyResume";
import { candidatePaths } from "../../../../routes/candidateRoutes";
import type { LetterTone } from "../../../models/CoverLetter";
import type { TailorLanguage } from "../../../models/TailoredCv";
import { requestTailoredCvAsync } from "../../../usecases/request-tailored-cv/RequestTailoredCvAsync";
import { aiRequestStorage } from "../../storage/aiRequestStorage";

/**
 * UC-060 : lancer l'adaptation puis ouvrir son écran, depuis l'offre ou depuis
 * les questions. L'id et la clé restent les mêmes tant que la demande n'a pas
 * abouti : un double envoi ne débite qu'une fois.
 */
export function useRequestTailoredCv(
  offerId: string,
  /** UC-114 : lancée depuis le parcours, l'écran du CV permet d'y revenir. */
  { fromApply = false }: { fromApply?: boolean } = {},
) {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const attempts = useRef(
    new Map<string, { tailoredCvId: string; idempotencyKey: string }>(),
  );
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  const request = async (
    language: TailorLanguage,
    letterTone: LetterTone | undefined,
  ) => {
    // Mêmes choix, mêmes ids ; d'autres choix font une autre demande.
    const choice = `${offerId}:${language}:${letterTone ?? ""}`;
    const ids = attempts.current.get(choice) ?? {
      tailoredCvId: generateUuid(),
      idempotencyKey: generateUuid(),
    };
    attempts.current.set(choice, ids);
    aiRequestStorage.remember(ids.tailoredCvId, {
      kind: "tailoring",
      offerId,
      language,
      letterTone,
    });
    setSending(true);
    setError(null);
    const result = await dispatch(
      requestTailoredCvAsync({ ...ids, offerId, language, letterTone }),
    );
    setSending(false);
    if (requestTailoredCvAsync.fulfilled.match(result)) {
      attempts.current.delete(choice);
      const { tailoredCvId } = result.payload;
      void navigate(
        withApplyResume(
          candidatePaths.tailoredCv(tailoredCvId),
          fromApply ? { offerId, tailoredCvId, step: "cv" } : null,
        ),
      );
    } else setError(result.payload ?? { kind: "unknown" });
  };

  return { request, sending, error };
}
