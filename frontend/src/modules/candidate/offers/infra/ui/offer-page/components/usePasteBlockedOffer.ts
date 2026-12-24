import { useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../../routes/candidateRoutes";
import {
  offerTextProblem,
  pastedOfferText,
  submittedLinkOf,
} from "../../../../models/offerInput";
import { submitJobOfferAsync } from "../../../../usecases/submit-job-offer/SubmitJobOfferAsync";
import { offersErrorMessage } from "../../offersErrorMessage";

/**
 * UC-052 R4 : le site bloque la lecture automatique, mais le candidat voit la
 * page : il l'ouvre, copie tout, revient, et un appui colle et envoie l'annonce.
 */
export function usePasteBlockedOffer() {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const location = useLocation();
  const { formatMessage } = useI18n();

  // 3. État local
  const [pending, setPending] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  // 6. Actions
  const readAndSubmit = async () => {
    let copied: string;
    try {
      copied = await navigator.clipboard.readText();
    } catch {
      // Presse-papiers refusé ou absent : le champ « Texte » reste possible.
      void navigate(candidatePaths.newOfferFrom("text"));
      return;
    }

    const text = pastedOfferText(copied);
    const problem = offerTextProblem(text);
    if (problem) {
      setErrorMessage(formatMessage({ id: `offers.blocked.${problem}` }));
      return;
    }

    const result = await dispatch(
      submitJobOfferAsync({ offerId: generateUuid(), source: "text", text }),
    );
    if (submitJobOfferAsync.fulfilled.match(result))
      void navigate(candidatePaths.offer(result.payload.offerId), {
        replace: true,
      });
    else
      setErrorMessage(
        offersErrorMessage(
          result.payload ?? { kind: "unknown" },
          formatMessage,
        ),
      );
  };

  const paste = async () => {
    if (pending) return;
    setErrorMessage(null);
    setPending(true);
    await readAndSubmit();
    setPending(false);
  };

  // 7. Contrat rendu à la vue
  return {
    link: submittedLinkOf(location.state),
    captureHref: candidatePaths.newOfferFrom("capture"),
    pending,
    errorMessage,
    paste: () => void paste(),
  };
}

export type PasteBlockedOfferBehavior = ReturnType<typeof usePasteBlockedOffer>;
