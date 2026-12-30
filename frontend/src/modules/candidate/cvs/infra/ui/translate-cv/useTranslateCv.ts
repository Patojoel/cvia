import { useRef, useState } from "react";
import { useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import type { TailorLanguage } from "../../../models/TailoredCv";
import {
  canAffordTranslation,
  TRANSLATION_COST,
  translationTargets,
} from "../../../models/translation";
import { requestCvTranslationAsync } from "../../../usecases/request-cv-translation/RequestCvTranslationAsync";
import { aiRequestStorage } from "../../storage/aiRequestStorage";
import { cvsErrorMessage } from "../cvsErrorMessage";

export interface TranslateCvOptions {
  /** `null` : le CV global. */
  sourceCvId: string | null;
  /** La langue du CV ; `null` si elle ne se devine pas. */
  language: TailorLanguage | null;
}

/**
 * UC-097 : demander la traduction puis ouvrir le nouveau CV. L'id et la clé
 * restent les mêmes tant que la demande n'a pas abouti : un double envoi ne
 * débite qu'une fois.
 */
export function useTranslateCv({ sourceCvId, language }: TranslateCvOptions) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 3. État local
  const attempts = useRef(
    new Map<string, { translationId: string; idempotencyKey: string }>(),
  );
  const [sending, setSending] = useState<TailorLanguage | null>(null);
  const [failed, setFailed] = useState<{
    target: TailorLanguage;
    error: ErrorState;
  } | null>(null);

  // 4. Lectures
  const balance = useGetMyCreditsQuery().data?.balance;

  // 6. Actions
  const translate = async (target: TailorLanguage) => {
    const key = `${sourceCvId}:${target}`;
    const ids = attempts.current.get(key) ?? {
      translationId: generateUuid(),
      idempotencyKey: generateUuid(),
    };
    attempts.current.set(key, ids);
    aiRequestStorage.remember(ids.translationId, {
      kind: "translation",
      sourceCvId,
      language: target,
    });
    setSending(target);
    setFailed(null);
    const result = await dispatch(
      requestCvTranslationAsync({ ...ids, sourceCvId, language: target }),
    );
    setSending(null);
    if (requestCvTranslationAsync.fulfilled.match(result)) {
      attempts.current.delete(key);
      void navigate(candidatePaths.tailoredCv(result.payload.tailoredCvId));
    } else setFailed({ target, error: result.payload ?? { kind: "unknown" } });
  };

  // 7. Contrat rendu à la vue
  return {
    targets: translationTargets(language),
    cost: TRANSLATION_COST,
    balance: balance ?? null,
    canAfford: canAffordTranslation(balance),
    sending,
    translate: (target: TailorLanguage) => void translate(target),
    errorMessage: failed ? cvsErrorMessage(failed.error, formatMessage) : null,
    /** La même langue, avec la même clé : rien n'est débité deux fois. */
    retry:
      failed && canRetry(failed.error)
        ? () => void translate(failed.target)
        : undefined,
  };
}

export type TranslateCvBehavior = ReturnType<typeof useTranslateCv>;
