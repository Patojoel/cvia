import { useEffect, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useCvPaperSettings } from "@/modules/candidate/documents/infra/ui/components/useCvPaperSettings";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import {
  improvementOffer,
  type ImprovableSection,
} from "../../../../models/cvImprovement";
import type { CvSection } from "../../../../models/CvSections";
import { needsAdvice, scoreAdvice } from "../../../../models/cvScore";
import { cvOverviewRows } from "../../../../models/cvOverview";
import type { GlobalCv } from "../../../../models/GlobalCv";
import { deleteGlobalCvAsync } from "../../../../usecases/delete-global-cv/DeleteGlobalCvAsync";
import { useGetMyGlobalCvQuery } from "../../../api/cvsApi";
import { cvsLocalStorage } from "../../../storage/cvsLocalStorage";
import { cvsErrorMessage } from "../../cvsErrorMessage";
import { useUpdateTailoredCvs } from "../../update-tailored-cvs/useUpdateTailoredCvs";

/** Le message « CV global enregistré » reste 4 s. */
const SAVED_NOTICE_MS = 4000;

/**
 * E08 (UC-035, UC-037) : le CV global enregistré, lu simplement, avec son
 * aperçu et son score ; Modifier et Supprimer juste à côté.
 */
export function useCvOverview(initial: GlobalCv) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const location = useLocation();
  const { formatMessage, formatDate } = useI18n();

  // 2. Lectures
  const query = useGetMyGlobalCvQuery();
  const cv = query.data ?? initial;
  const paper = useCvPaperSettings();

  // 3. État local
  const [justSaved] = useState(
    (location.state as { saved?: boolean } | null)?.saved === true,
  );
  const [savedNotice, setSavedNotice] = useState(justSaved);
  // UC-067 : un CV global enregistré propose de mettre à jour les CV adaptés.
  const updates = useUpdateTailoredCvs(justSaved);
  const [confirming, setConfirming] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);
  const [improveLater, setImproveLater] = useState(() =>
    cvsLocalStorage.isImproveLater(initial.id),
  );

  // 6. Effet : le message d'enregistrement s'efface seul.
  useEffect(() => {
    if (!savedNotice) return;
    const timer = window.setTimeout(
      () => setSavedNotice(false),
      SAVED_NOTICE_MS,
    );
    return () => window.clearTimeout(timer);
  }, [savedNotice]);

  // 5. Actions
  const remove = async () => {
    setDeleting(true);
    setError(null);
    const result = await dispatch(deleteGlobalCvAsync());
    setDeleting(false);
    if (deleteGlobalCvAsync.fulfilled.match(result)) {
      // L'écran repasse à « Créer mon CV global » quand le CV se relit (404).
      cvsLocalStorage.clearUnsaved(cv.id);
      setConfirming(false);
    } else {
      setError(result.payload ?? { kind: "unknown" });
    }
  };

  // 4. Valeurs dérivées
  const offer = improvementOffer(cv.document, improveLater);

  // 5. Navigation vers l'éditeur : une section à ouvrir, ou une amélioration (UC-047).
  const improveIn = (sections: ImprovableSection[]) =>
    void navigate(candidatePaths.cvEdit, { state: { improve: sections } });
  const editIn = (section: CvSection) =>
    void navigate(candidatePaths.cvEdit, { state: { open: [section] } });

  // 7. Contrat rendu à la vue
  return {
    document: cv.document,
    fullName: cv.document.identity.fullName,
    headline: cv.document.identity.headline,
    savedOn: formatDate(cv.updatedAt, { dateStyle: "short" }),
    score: cv.score,
    isRescoring: query.isFetching,
    rows: cvOverviewRows(cv.document),
    paper,
    savedNotice,
    updates,
    edit: () => void navigate(candidatePaths.cvEdit),
    openLayout: () => void navigate(candidatePaths.cvLayout),
    improveOffer: offer
      ? {
          credits: offer.credits,
          start: () => improveIn(offer.sections),
          later: () => {
            cvsLocalStorage.setImproveLater(cv.id);
            setImproveLater(true);
          },
        }
      : null,
    /** Le bouton « Conseils » à côté du score, tant que le CV n'est pas à 100. */
    advice: needsAdvice(cv.score)
      ? scoreAdvice(cv.score, cv.document).map((advice) => {
          const { editSection, improve } = advice;
          return {
            tip: advice.tip,
            edit: editSection ? () => editIn(editSection) : null,
            improve: improve
              ? {
                  credits: improve.credits,
                  start: () => improveIn([improve.section]),
                }
              : null,
          };
        })
      : [],
    remove: {
      isAsking: confirming,
      ask: () => {
        setError(null);
        setConfirming(true);
      },
      setOpen: (open: boolean) => setConfirming(open),
      deleting,
      errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
      confirm: () => void remove(),
    },
  };
}

export type CvOverviewBehavior = ReturnType<typeof useCvOverview>;
