import { useParams } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useListMyTailoredCvsQuery } from "@/modules/candidate/cvs/infra/api/tailoredCvsApi";
import { hasCvForOffer } from "@/modules/candidate/cvs/models/TailoredCv";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  isDeadlinePassed,
  isoDay,
  offerPollingInterval,
  offerEmployer,
} from "../../../models/JobOffer";
import { canPasteBlockedOffer } from "../../../models/offerInput";
import { offersApi, useGetMyJobOfferQuery } from "../../api/offersApi";
import { offersErrorMessage } from "../offersErrorMessage";
import { useRetryOfferReading } from "./useRetryOfferReading";

/**
 * E10 : l'offre se relit toutes les 2 s tant qu'elle est lue (le candidat peut
 * partir et revenir) ; prête, sa fiche et son score ; en échec, pourquoi et les
 * deux autres manières de la donner.
 */
export function useOfferPage() {
  // 1. Paramètres et outils
  const { offerId = "" } = useParams();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const cached = offersApi.endpoints.getMyJobOffer.useQueryState(offerId);
  const query = useGetMyJobOfferQuery(offerId, {
    pollingInterval: offerPollingInterval(cached.data),
  });
  const offer = query.data;
  const tailoredCvs = useListMyTailoredCvsQuery().data;

  // 4. Valeurs dérivées
  const sheet = offer?.status === "ready" ? offer.sheet : null;
  const failedSource =
    offer?.source === "link"
      ? "link"
      : offer?.source === "image"
        ? "capture"
        : offer?.source === "search"
          ? null
          : "text";

  // 6. Actions
  const reading = useRetryOfferReading(offer);

  // 7. Contrat rendu à la vue
  return {
    isLoading: query.isLoading,
    isError: query.isError && !offer,
    error: query.error,
    isRetrying: query.isFetching,
    retry: () => void query.refetch(),
    isReading: offer?.status === "reading",
    failure:
      offer?.status === "failed"
        ? offersErrorMessage(
            { kind: "server", code: offer.errorCode ?? "AI_FAILED" },
            formatMessage,
          )
        : null,
    // Le renvoi refusé remplace le message de la lecture : un seul à la fois.
    resendMessage: reading.errorMessage,
    isResending: reading.pending,
    retryReading: reading.retry,
    canPaste:
      offer?.status === "failed" &&
      canPasteBlockedOffer(offer.source, offer.errorCode),
    // R4 : un lien illisible propose la capture et le texte.
    otherWays: (["link", "capture", "text"] as const)
      .filter((source) => source !== failedSource)
      .map((source) => ({ source, href: candidatePaths.newOfferFrom(source) })),
    offer: sheet && offer ? offer : null,
    // Avec un CV pour cette offre, « Postuler » est déjà le bouton principal.
    showApplyCard: !hasCvForOffer(tailoredCvs, offerId),
    sheet,
    employer: sheet ? offerEmployer(sheet) : "",
    deadlinePassed: sheet ? isDeadlinePassed(sheet, isoDay(new Date())) : false,
  };
}

export type OfferPageBehavior = ReturnType<typeof useOfferPage>;
