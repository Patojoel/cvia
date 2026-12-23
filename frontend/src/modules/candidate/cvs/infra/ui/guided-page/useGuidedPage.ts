import { useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import type { CvDocument } from "../../../models/CvDocument";
import type { CvSection } from "../../../models/CvSections";
import {
  canAfford,
  canCompose,
  balanceAfter,
  CV_CREATION_COST,
  FINISH_STEP,
  firstQuestionOf,
  nextStep,
  previousStep,
  progressOf,
  resumeStep,
  sectionSummaries,
  type GuidedStep,
} from "../../../models/guidedFlow";
import { TAILOR_WITH_LETTER_COST } from "../../../models/CoverLetter";
import { completeCvDraftAsync } from "../../../usecases/complete-cv-draft/CompleteCvDraftAsync";
import { requestTailoredCvFromDraftAsync } from "../../../usecases/request-tailored-cv-from-draft/RequestTailoredCvFromDraftAsync";
import { saveCvDraftAsync } from "../../../usecases/save-cv-draft/SaveCvDraftAsync";
import { useGetMyCvDraftQuery } from "../../api/cvsApi";
import { cvsErrorMessage } from "../cvsErrorMessage";

/**
 * UC-031 (E06) : une question par écran ; chaque « Suivant » ou « Passer »
 * garde les réponses (R2). À la fin, « Créer mon CV » réserve 3 crédits (R4) ;
 * solde trop bas : recharger, les réponses restent (R7).
 * UC-063 : venu d'une offre (`?offer=`), la fin crée le CV global puis le CV
 * adapté à cette offre, pour 4 crédits débités à la fin seulement.
 */
export function useGuidedPage() {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage } = useI18n();
  const [params] = useSearchParams();
  const offerId = params.get("offer");
  const offerLanguage = params.get("language") === "en" ? "en" : "fr";

  // 2. Lectures
  const draftQuery = useGetMyCvDraftQuery();
  const creditsQuery = useGetMyCreditsQuery();

  // 3. État local : le brouillon se copie une fois, puis vit ici.
  const [local, setLocal] = useState<{
    document: CvDocument;
    step: GuidedStep;
  } | null>(null);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);
  const [idempotencyKey] = useState(generateUuid);
  const [tailoredCvId] = useState(generateUuid);

  if (local === null && draftQuery.data) {
    setLocal({
      document: draftQuery.data.document,
      step: resumeStep(draftQuery.data.step),
    });
  }

  // 4. Valeurs dérivées
  const document = local?.document;
  const step = local?.step ?? FINISH_STEP;
  const balance = creditsQuery.data?.balance;
  const cost = offerId ? TAILOR_WITH_LETTER_COST : CV_CREATION_COST;

  // 5. Actions
  const goTo = async (target: GuidedStep) => {
    if (!local) return;
    setError(null);
    setSaving(true);
    const result = await dispatch(
      saveCvDraftAsync({ document: local.document, step: target }),
    );
    setSaving(false);
    if (saveCvDraftAsync.fulfilled.match(result)) {
      setLocal({ ...local, step: target });
      window.scrollTo({ top: 0 });
    } else setError(result.payload ?? { kind: "unknown" });
  };

  const create = async () => {
    if (!local) return;
    setError(null);
    setSaving(true);
    const saved = await dispatch(
      saveCvDraftAsync({ document: local.document, step: FINISH_STEP }),
    );
    if (!saveCvDraftAsync.fulfilled.match(saved)) {
      setSaving(false);
      setError(saved.payload ?? { kind: "unknown" });
      return;
    }

    if (offerId) {
      const result = await dispatch(
        requestTailoredCvFromDraftAsync({
          tailoredCvId,
          offerId,
          language: offerLanguage,
          idempotencyKey,
        }),
      );
      setSaving(false);
      if (requestTailoredCvFromDraftAsync.fulfilled.match(result))
        void navigate(candidatePaths.tailoredCv(result.payload.tailoredCvId), {
          replace: true,
        });
      else setError(result.payload ?? { kind: "unknown" });
      return;
    }

    const result = await dispatch(completeCvDraftAsync({ idempotencyKey }));
    setSaving(false);
    if (completeCvDraftAsync.fulfilled.match(result)) {
      void navigate(candidatePaths.aiJob(result.payload.jobId), {
        replace: true,
      });
    } else {
      setError(result.payload ?? { kind: "unknown" });
    }
  };

  // 7. Contrat rendu à la vue
  return {
    isInitialLoading: draftQuery.isLoading,
    isError: draftQuery.isError,
    loadError: draftQuery.error,
    isRetrying: draftQuery.isFetching,
    retry: () => void draftQuery.refetch(),
    document,
    change: (next: CvDocument) =>
      local && setLocal({ ...local, document: next }),
    step,
    isFinish: step === FINISH_STEP,
    progress: step === FINISH_STEP ? null : progressOf(step),
    summaries: document ? sectionSummaries(document) : [],
    saving,
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    isInsufficient: error?.code === "INSUFFICIENT_CREDITS",
    canGoBack: previousStep(step) !== null,
    back: () => {
      const target = previousStep(step);
      if (target) void goTo(target);
    },
    next: () => void goTo(nextStep(step)),
    skip: () => void goTo(nextStep(step)),
    openSection: (section: CvSection) => void goTo(firstQuestionOf(section)),
    forOffer: offerId !== null,
    cost,
    balance,
    balanceAfter: balanceAfter(balance, cost),
    canAfford: canAfford(balance, cost),
    canCreate: !!document && canCompose(document),
    create: () => void create(),
  };
}

export type GuidedPageBehavior = ReturnType<typeof useGuidedPage>;
