import { useState } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { ErrorState } from "@/shared/errors/getErrorState";

import type { SendChannel } from "../../../models/Application";
import {
  isMessageComplete,
  isRecipientValid,
  mailUrls,
  offerPage,
  whatsAppUrl,
  type ApplicationContent,
  type ApplicationDraft,
  type ApplicationMessage,
} from "../../../models/ApplicationMessage";
import { ApplicationsFactory } from "../../repo/factory/ApplicationsFactory";
import { applicationsErrorMessage } from "../applicationsErrorMessage";
import { PDF, useApplicationFiles } from "./useApplicationFiles";

/** Ce téléphone sait partager un fichier vers une autre application. */
const canShareFiles = (): boolean =>
  navigator.canShare?.({
    files: [new File([""], "cv.pdf", { type: PDF })],
  }) === true;

export interface MessageComposerOptions {
  draft: ApplicationDraft;
  dialCode: string;
  /** `null` : le CV global. */
  tailoredCvId: string | null;
  /** Note l'envoi ; rend le refus, sinon `null`. */
  onSend: (content: ApplicationContent) => Promise<ErrorState | null>;
}

/**
 * UC-090, UC-092 : relire le message, ouvrir son e-mail ou WhatsApp où tout est
 * déjà écrit, l'envoyer soi-même avec son CV, puis le dire : la candidature
 * entre alors dans le suivi.
 */
export function useMessageComposer({
  draft,
  dialCode,
  tailoredCvId,
  onSend,
}: MessageComposerOptions) {
  // 1. Paramètres et outils
  const { formatMessage } = useI18n();

  // 2. Lectures
  const files = useApplicationFiles({
    tailoredCvId,
    language: draft.cvLanguage,
    hasLetter: draft.hasLetter,
  });

  // 3. État local
  const [channel, setChannel] = useState<SendChannel>(draft.channel);
  const [messages, setMessages] = useState(() =>
    ApplicationsFactory.toMessages(draft, dialCode),
  );
  const [withLetter, setWithLetter] = useState(draft.hasLetter);
  const [touched, setTouched] = useState(false);
  const [opened, setOpened] = useState<"files" | "shared" | null>(null);
  const [shareRefused, setShareRefused] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const content: ApplicationContent = { channel, ...messages[channel] };
  const isRecipientOk = isRecipientValid(channel, content.recipient);
  const shares =
    channel === "whatsapp" &&
    content.recipient.trim() === "" &&
    !shareRefused &&
    canShareFiles();
  const mail = mailUrls(content);

  // 5. Actions
  const write = (change: Partial<ApplicationMessage>) =>
    setMessages((current) => ({
      ...current,
      [channel]: { ...current[channel], ...change },
    }));

  const selectChannel = (next: SendChannel) => {
    setChannel(next);
    setOpened(null);
    setTouched(false);
    setError(null);
  };

  /** Le lien ouvre l'application ; les fichiers rejoignent l'appareil au même moment. */
  const open = () => {
    setError(null);
    files.save(withLetter);
    setOpened("files");
  };

  const share = async () => {
    setError(null);
    try {
      await navigator.share({
        files: await files.read(withLetter),
        text: content.body,
      });
      setOpened("shared");
    } catch (shareError: unknown) {
      const closed =
        shareError instanceof DOMException && shareError.name === "AbortError";
      // Partage refusé par le téléphone : le CV se télécharge, et le lien WhatsApp prend le relais.
      if (!closed) {
        setShareRefused(true);
        open();
      }
    }
  };

  const markSent = async () => {
    setTouched(true);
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
    channel,
    selectChannel,
    content,
    setRecipient: (recipient: string) => write({ recipient }),
    setSubject: (subject: string) => write({ subject }),
    setBody: (body: string) => write({ body }),
    leaveRecipient: () => setTouched(true),
    /** Le champ vide se dit avant d'essayer ; une faute, seulement après l'avoir quitté. */
    recipientState: isRecipientOk
      ? ("ok" as const)
      : content.recipient.trim() === ""
        ? ("missing" as const)
        : touched
          ? ("invalid" as const)
          : ("ok" as const),
    offerHref: offerPage(draft.offerUrl),
    letter: draft.hasLetter
      ? { isJoined: withLetter, set: setWithLetter }
      : null,
    isTailored: tailoredCvId !== null,
    filesStatus: files.status,
    retryFiles: files.retry,
    canOpen: isMessageComplete(content),
    openHref:
      channel === "email"
        ? mail.app
        : whatsAppUrl(content.recipient, content.body),
    gmailHref: mail.gmail,
    shares,
    opened,
    open,
    share: () => void share(),
    canMarkSent: isMessageComplete(content) && !isSaving,
    isSaving,
    markSent: () => void markSent(),
    errorMessage: error ? applicationsErrorMessage(error, formatMessage) : null,
  };
}

export type MessageComposerBehavior = ReturnType<typeof useMessageComposer>;
