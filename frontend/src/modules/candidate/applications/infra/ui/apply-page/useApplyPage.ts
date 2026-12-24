import { useState } from "react";
import { useNavigate, useParams, useSearchParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { useGetMyJobOfferQuery } from "../../../../offers/infra/api/offersApi";
import { offerEmployer } from "../../../../offers/models/JobOffer";
import {
  candidatePaths,
  GLOBAL_CV_CHOICE,
} from "../../../../routes/candidateRoutes";
import {
  needsNewSend,
  type ApplicationContent,
} from "../../../models/ApplicationMessage";
import { sendApplicationAsync } from "../../../usecases/send-application/SendApplicationAsync";
import { useGetApplicationDraftQuery } from "../../api/applicationsApi";
import { useDialCode } from "../message-composer/useDialCode";

const newIds = () => ({
  applicationId: generateUuid(),
  sendId: generateUuid(),
});

/**
 * UC-090 : postuler à une offre, en deux temps : le CV à envoyer, puis le
 * message. Le CV choisi est dans l'adresse (`?cv=`) : le retour du téléphone
 * ramène au choix.
 */
export function useApplyPage() {
  // 1. Paramètres et outils
  const { offerId = "" } = useParams();
  const [search] = useSearchParams();
  const navigate = useNavigate();
  const dispatch = useAppDispatch();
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

  // 3. État local : les ids restent les mêmes tant que l'envoi n'a pas été refusé.
  const [ids, setIds] = useState(newIds);

  // 4. Valeurs dérivées
  const sheet = offerQuery.data?.sheet ?? null;
  const failed = offerQuery.isError ? offerQuery : draftQuery;

  // 5. Actions
  const send = async (
    content: ApplicationContent,
    withLetter: boolean,
  ): Promise<ErrorState | null> => {
    const result = await dispatch(
      sendApplicationAsync({
        ...ids,
        offerId,
        tailoredCvId,
        content,
        withLetter,
      }),
    );
    if (sendApplicationAsync.fulfilled.match(result)) {
      void navigate(candidatePaths.applicationSent(ids.applicationId), {
        replace: true,
      });
      return null;
    }
    const error = result.payload ?? { kind: "unknown" };
    if (needsNewSend(error)) setIds(newIds());
    return error;
  };

  // 7. Contrat rendu à la vue
  return {
    offerId,
    offerTitle: sheet?.title || formatMessage({ id: "applications.untitled" }),
    offerLanguage: sheet?.language ?? null,
    employer: sheet ? offerEmployer(sheet) : "",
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
    send,
  };
}

export type ApplyPageBehavior = ReturnType<typeof useApplyPage>;
