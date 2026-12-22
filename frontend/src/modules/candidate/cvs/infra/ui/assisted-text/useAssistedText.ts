import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { missionsToText } from "../../../models/CvDocument";
import { rewriteTextAsync } from "../../../usecases/rewrite-text/RewriteTextAsync";
import { transcribeAudioAsync } from "../../../usecases/transcribe-audio/TranscribeAudioAsync";
import { cvsErrorMessage } from "../cvsErrorMessage";

/**
 * UC-032 et UC-033 : un champ long du parcours, avec une reformulation
 * proposée (acceptée, modifiée ou refusée : R6) et une réponse vocale dont le
 * texte s'ajoute au champ, à relire avant de valider.
 */
export function useAssistedText({
  kind,
  value,
  onChange,
}: {
  kind: "summary" | "missions";
  value: string;
  onChange: (value: string) => void;
}) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const { formatMessage, language } = useI18n();
  const lang = language === "En" ? "en" : "fr";

  // 3. État local
  const [proposal, setProposal] = useState<string[] | null>(null);
  const [rewriting, setRewriting] = useState(false);
  const [transcribing, setTranscribing] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 5. Actions
  const rewrite = async () => {
    setError(null);
    setRewriting(true);
    const result = await dispatch(
      rewriteTextAsync({ text: value.trim(), kind, language: lang }),
    );
    setRewriting(false);
    if (rewriteTextAsync.fulfilled.match(result)) setProposal(result.payload);
    else setError(result.payload ?? { kind: "unknown" });
  };

  const transcribe = async (audio: Blob) => {
    setError(null);
    setTranscribing(true);
    const result = await dispatch(
      transcribeAudioAsync({ audio, language: lang }),
    );
    setTranscribing(false);
    if (transcribeAudioAsync.fulfilled.match(result)) {
      const text = result.payload.trim();
      if (text)
        onChange(
          value.trim()
            ? `${value.trimEnd()}${kind === "missions" ? "\n" : " "}${text}`
            : text,
        );
    } else setError(result.payload ?? { kind: "unknown" });
  };

  const proposalText = proposal
    ? kind === "missions"
      ? missionsToText(proposal)
      : proposal.join(" ")
    : "";

  // 7. Contrat rendu à la vue
  return {
    canRewrite: value.trim().length >= 3 && !rewriting,
    rewriting,
    transcribing,
    proposal,
    error: error ? cvsErrorMessage(error, formatMessage) : null,
    rewrite: () => void rewrite(),
    transcribe: (audio: Blob) => void transcribe(audio),
    /** Accepter : la proposition remplace la réponse. */
    accept: () => {
      onChange(proposalText);
      setProposal(null);
    },
    /** Modifier : la proposition remplace la réponse, à retoucher dans le champ. */
    edit: () => {
      onChange(proposalText);
      setProposal(null);
    },
    /** Garder la mienne : rien ne change. */
    keepMine: () => setProposal(null),
  };
}

export type AssistedTextBehavior = ReturnType<typeof useAssistedText>;
