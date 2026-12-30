import { useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import {
  OFFER_IMAGE_ACCEPT,
  OFFER_TEXT_MAX,
  offerImageProblem,
  offerLinkProblem,
  offerTextProblem,
  sourceTabOf,
  type OfferSourceTab,
} from "../../../models/offerInput";
import type { SubmitJobOfferCommand } from "../../../usecases/submit-job-offer/SubmitJobOfferCommand";
import { submitJobOfferAsync } from "../../../usecases/submit-job-offer/SubmitJobOfferAsync";
import { offersErrorMessage } from "../offersErrorMessage";

/**
 * E09, UC-050 à UC-052 : donner une offre par son lien, sa capture ou son texte,
 * puis aller à sa fiche (E10), où la lecture se suit. Le même id est renvoyé
 * tant que rien ne change : un double appui ne crée pas deux offres.
 */
export function useNewOfferPage() {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { formatMessage, formatNumber } = useI18n();
  const [params, setParams] = useSearchParams();
  const tab = sourceTabOf(params.get("source"));

  // 3. État local
  const [url, setUrl] = useState("");
  const [text, setText] = useState("");
  const [image, setImage] = useState<File | null>(null);
  const [offerId, setOfferId] = useState(generateUuid);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const problems: Record<OfferSourceTab, string | null> = {
    link: offerLinkProblem(url),
    capture: image ? offerImageProblem(image) : "empty",
    text: offerTextProblem(text),
  };
  const problem = problems[tab];
  const visibleProblem = problem === "empty" ? null : problem;

  const command = (): SubmitJobOfferCommand | null => {
    if (tab === "link") return { offerId, source: "link", url };
    if (tab === "text") return { offerId, source: "text", text };
    return image
      ? { offerId, source: "image", image, fileName: image.name }
      : null;
  };

  const changed = () => {
    setError(null);
    setOfferId(generateUuid());
  };

  // 5. Actions
  const submit = async () => {
    const next = command();
    if (!next || problem || pending) return;
    setError(null);
    setPending(true);
    const result = await dispatch(submitJobOfferAsync(next));
    setPending(false);
    if (submitJobOfferAsync.fulfilled.match(result))
      // Le lien suit l'offre : si le site bloque la lecture, E10 propose de le rouvrir.
      void navigate(candidatePaths.offer(result.payload.offerId), {
        state: next.source === "link" ? { link: next.url } : null,
      });
    else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    tab,
    selectTab: (next: string) => {
      setParams({ source: sourceTabOf(next) }, { replace: true });
      setError(null);
    },
    url,
    setUrl: (value: string) => {
      setUrl(value);
      changed();
    },
    text,
    textLength: formatNumber(text.trim().length),
    textMax: formatNumber(OFFER_TEXT_MAX),
    setText: (value: string) => {
      setText(value);
      changed();
    },
    imageAccept: OFFER_IMAGE_ACCEPT,
    image,
    imageSize: image
      ? formatNumber(Math.max(1, Math.round(image.size / 1024)))
      : "",
    chooseImage: (file: File | null) => {
      setImage(file);
      changed();
    },
    problemMessage: visibleProblem
      ? formatMessage({
          id: `offers.new.problems.${tab}.${visibleProblem}` as LocalMessage,
        })
      : null,
    canSubmit: problem === null && !pending,
    pending,
    submit: () => void submit(),
    errorMessage: error ? offersErrorMessage(error, formatMessage) : null,
    /** Ce qui est à l'écran maintenant, avec le même id tant que rien n'a changé. */
    retry:
      canRetry(error) && problem === null ? () => void submit() : undefined,
  };
}

export type NewOfferPageBehavior = ReturnType<typeof useNewOfferPage>;
