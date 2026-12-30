import {
  useLocation,
  useNavigate,
  useParams,
  useSearchParams,
} from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useGetMyJobOfferQuery } from "../../../../offers/infra/api/offersApi";
import { offerEmployer } from "../../../../offers/models/JobOffer";
import {
  candidatePaths,
  GLOBAL_CV_CHOICE,
} from "../../../../routes/candidateRoutes";
import { useGetApplicationDraftQuery } from "../../api/applicationsApi";
import { useDialCode } from "../message-composer/useDialCode";
import type { ApplyHeader } from "./components/ApplyScreen";

/**
 * UC-114 : ce qu'il faut pour postuler. Le CV choisi et l'étape sont dans
 * l'adresse (`?cv=&step=`) : le retour du téléphone suit les écrans.
 */
export function useApplyPage() {
  // 1. Paramètres et outils
  const { offerId = "" } = useParams();
  const [search] = useSearchParams();
  const navigate = useNavigate();
  const location = useLocation();
  const { formatMessage } = useI18n();
  const choice = search.get("cv");
  const tailoredCvId = choice === GLOBAL_CV_CHOICE ? null : choice;

  // 2. Lectures
  const offerQuery = useGetMyJobOfferQuery(offerId);
  const draftQuery = useGetApplicationDraftQuery(
    { offerId, tailoredCvId },
    { skip: choice === null },
  );
  const country = useDialCode();

  // 4. Valeurs dérivées
  const sheet = offerQuery.data?.sheet ?? null;
  const failed = offerQuery.isError ? offerQuery : draftQuery;
  const header: ApplyHeader = {
    title: sheet?.title || formatMessage({ id: "applications.untitled" }),
    employer: sheet ? offerEmployer(sheet) : "",
    step: "cv",
    // Ouvert directement (lien, nouvel onglet) : le retour mène à l'offre.
    back: () =>
      void (location.key === "default"
        ? navigate(candidatePaths.offer(offerId))
        : navigate(-1)),
  };

  // 7. Contrat rendu à la vue
  return {
    offerId,
    header,
    offerLanguage: sheet?.language ?? null,
    isLoading:
      offerQuery.isLoading ||
      (choice !== null && (draftQuery.isLoading || country.isLoading)),
    isError: offerQuery.isError || draftQuery.isError,
    error: failed.error,
    isRetrying: failed.isFetching,
    retry: () => void failed.refetch(),
    isChoosing: choice === null,
    tailoredCvId,
    draft: draftQuery.data ?? null,
    dialCode: country.dialCode,
  };
}

export type ApplyPageBehavior = ReturnType<typeof useApplyPage>;
