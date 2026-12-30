import { useState } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import {
  isMessageComplete,
  mailUrls,
  whatsAppUrl,
  type ApplicationContent,
} from "../../../models/ApplicationMessage";
import { applicationsErrorMessage } from "../applicationsErrorMessage";
import { PDF, type ApplicationFiles } from "./useApplicationFiles";

/** Ce téléphone sait partager un fichier vers une autre application. */
const canShareFiles = (): boolean =>
  navigator.canShare?.({
    files: [new File([""], "cv.pdf", { type: PDF })],
  }) === true;

/**
 * UC-090, UC-092 : ouvrir son e-mail ou WhatsApp où tout est déjà écrit, puis
 * dire que c'est envoyé : la candidature entre alors dans le suivi.
 */
export function useMessageSending({
  content,
  files,
  withLetter,
  onSend,
  onOpened,
}: {
  content: ApplicationContent;
  files: ApplicationFiles;
  withLetter: boolean;
  /** Note l'envoi ; rend le refus, sinon `null`. */
  onSend: (content: ApplicationContent) => Promise<ErrorState | null>;
  /** `shared` : les fichiers sont partis avec le message. */
  onOpened: (how: "link" | "shared") => void;
}) {
  // 1. Paramètres et outils
  const { formatMessage } = useI18n();

  // 3. État local
  const [shareRefused, setShareRefused] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const mail = mailUrls(content);

  // 5. Actions
  const open = () => {
    setError(null);
    onOpened("link");
  };

  const share = async () => {
    setError(null);
    try {
      await navigator.share({
        files: await files.read(withLetter),
        text: content.body,
      });
      onOpened("shared");
    } catch (shareError: unknown) {
      const closed =
        shareError instanceof DOMException && shareError.name === "AbortError";
      // Partage refusé par le téléphone : le CV se télécharge, et le lien WhatsApp prend le relais.
      if (!closed) {
        setShareRefused(true);
        files.save(withLetter);
      }
    }
  };

  const markSent = async () => {
    if (!isMessageComplete(content)) return;
    setIsSaving(true);
    setError(null);
    const refusal = await onSend(content);
    if (refusal) {
      setIsSaving(false);
      setError(refusal);
    }
  };

  // 7. Contrat rendu à la vue
  return {
    openHref:
      content.channel === "email"
        ? mail.app
        : whatsAppUrl(content.recipient, content.body),
    gmailHref: mail.gmail,
    /** Sans numéro, WhatsApp reçoit les fichiers par le partage du téléphone. */
    shares:
      content.channel === "whatsapp" &&
      content.recipient.trim() === "" &&
      !shareRefused &&
      canShareFiles(),
    open,
    share: () => void share(),
    canMarkSent: isMessageComplete(content) && !isSaving,
    isSaving,
    markSent: () => void markSent(),
    retryAction: error && canRetry(error) ? () => void markSent() : undefined,
    errorMessage: error ? applicationsErrorMessage(error, formatMessage) : null,
  };
}

export type MessageSendingBehavior = ReturnType<typeof useMessageSending>;
