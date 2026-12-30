import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";

import { LETTER_COST } from "../../../../../cvs/models/CoverLetter";
import { candidatePaths } from "../../../../../routes/candidateRoutes";
import { withApplyResume } from "../../../../models/applyResume";
import type { ApplyFlowBehavior } from "../useApplyFlow";

/**
 * UC-114 R3 : relire la lettre entière, ou s'en passer. Elle s'écrit et se
 * corrige sur son écran (UC-062).
 */
export function useLetterStep(flow: ApplyFlowBehavior) {
  // 1. Paramètres et outils
  const { formatMessage } = useI18n();

  // 2. Lectures
  const balance = useGetMyCreditsQuery(undefined, {
    skip: flow.tailoredCvId === null,
  }).data?.balance;

  // 4. Valeurs dérivées
  const letter = flow.letter.data;
  const isWriting = letter?.status === "writing";
  const body = isWriting ? null : (letter?.body ?? null);
  const view = flow.letter.isLoading
    ? ("loading" as const)
    : flow.letter.isError
      ? ("error" as const)
      : isWriting
        ? ("writing" as const)
        : body
          ? ("read" as const)
          : ("none" as const);

  // 5. Actions
  const decide = (isJoined: boolean) => {
    const changes = isJoined !== flow.saved.isJoined;
    flow.confirm({
      isJoined,
      ...(changes ? { downloadedWithLetter: null } : {}),
    });
  };

  // 7. Contrat rendu à la vue
  return {
    view,
    body,
    error: flow.letter.error,
    isRetrying: flow.letter.isRetrying,
    retry: flow.letter.retry,
    hasFailed: letter?.status === "failed",
    /** La lettre va avec un CV adapté à l'offre. */
    letterHref:
      flow.tailoredCvId === null
        ? null
        : withApplyResume(candidatePaths.tailoredCvLetter(flow.tailoredCvId), {
            offerId: flow.offerId,
            tailoredCvId: flow.tailoredCvId,
            step: "letter",
          }),
    adaptHref: candidatePaths.apply(flow.offerId),
    cost: LETTER_COST,
    balance: balance ?? null,
    isShort: balance !== undefined && balance < LETTER_COST,
    shortage: formatMessage({
      id: "applications.choice.notEnough",
      values: { balance: balance ?? 0, cost: LETTER_COST },
    }),
    /** Une lettre corrigée se télécharge de nouveau. */
    leave: () => flow.change({ downloadedWithLetter: null }),
    join: () => decide(true),
    skip: () => decide(false),
  };
}

export type LetterStepBehavior = ReturnType<typeof useLetterStep>;
