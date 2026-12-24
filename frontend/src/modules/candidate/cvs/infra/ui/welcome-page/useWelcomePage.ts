import { useState } from "react";
import { useNavigate } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import { usePhotoPage } from "@/modules/candidate/documents/infra/ui/photo-page/usePhotoPage";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { matchingChoices, occupationTitles } from "../../../models/CvChoices";
import type { CvIdentity } from "../../../models/CvDocument";
import {
  firstNameOf,
  missingAnswer,
  nextWelcomeStep,
  paperFocus,
  pendingSections,
  previousWelcomeStep,
  resumeWelcomeStep,
  WELCOME_STAGES,
  welcomeStageIndex,
  withAccountContact,
  type WelcomeStep,
} from "../../../models/firstCvFlow";
import { useCvChoices } from "../first-cv/useCvChoices";
import { useCvDraft } from "../first-cv/useCvDraft";

/**
 * UC-038 R1 à R3 : après la connexion, l'identité en quatre questions, gardée
 * pour tous les CV, puis « Avez-vous déjà un CV ? ». Le téléphone et l'e-mail
 * viennent du compte.
 */
export function useWelcomePage() {
  // 1. Outils
  const navigate = useNavigate();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const draft = useCvDraft();
  const { choices } = useCvChoices();
  const { data: me } = useGetMeQuery();
  const photo = usePhotoPage();

  // 3. État local
  const [move, setMove] = useState<{
    step: WelcomeStep;
    isBack: boolean;
  } | null>(null);
  // Le compte remplit les cases vides une seule fois : une case effacée le reste.
  const [isPrefilled, setIsPrefilled] = useState(false);
  if (!isPrefilled && draft.document && me) {
    setIsPrefilled(true);
    draft.setDocument(withAccountContact(draft.document, me));
  }

  // 4. Valeurs dérivées
  const document = draft.document;
  const step =
    move?.step ??
    (draft.loaded
      ? resumeWelcomeStep(draft.loaded.step, draft.loaded.document)
      : "identity.name");
  const missing = document ? missingAnswer(step, document, undefined) : null;
  const identity = document?.identity;

  // 5. Actions
  const goTo = (target: WelcomeStep, isBack: boolean) => {
    if (!document) return;
    setMove({ step: target, isBack });
    void draft.save(document, target);
  };
  const leaveFor = async (path: string) => {
    await draft.whenSaved();
    void navigate(path);
  };
  const previous = previousWelcomeStep(step);

  // 7. Contrat rendu à la vue
  return {
    isLoading: !document && !draft.isError,
    isError: draft.isError,
    error: draft.error,
    isRetrying: draft.isRetrying,
    retry: draft.retry,
    isUnsaved: draft.isUnsaved,
    document,
    step,
    isFirst: move === null,
    isBack: move?.isBack ?? false,
    stages: WELCOME_STAGES,
    stage: welcomeStageIndex(step),
    paperFocus: paperFocus(step),
    pendingSections: pendingSections(step),
    firstName: document ? firstNameOf(document) : "",
    change: (change: Partial<CvIdentity>) => {
      if (document && identity)
        draft.setDocument({
          ...document,
          identity: { ...identity, ...change },
        });
    },
    occupations: matchingChoices(
      occupationTitles(choices),
      identity?.headline ?? "",
    ),
    cities: matchingChoices(choices.cities, identity?.city ?? ""),
    photo,
    missing: missing
      ? formatMessage({ id: `firstCv.missing.${missing}` })
      : null,
    next: () => goTo(nextWelcomeStep(step), false),
    back: previous ? () => goTo(previous, true) : undefined,
    create: () => void leaveFor(candidatePaths.cvGuided),
    importCv: () => void leaveFor(candidatePaths.cvImport),
    later: () => void leaveFor(candidatePaths.home),
  };
}

export type WelcomePageBehavior = ReturnType<typeof useWelcomePage>;
