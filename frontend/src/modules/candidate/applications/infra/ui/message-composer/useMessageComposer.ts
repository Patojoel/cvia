import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { useGetMyGlobalCvQuery } from "../../../../cvs/infra/api/cvsApi";
import { useCvPaperSettings } from "../../../../documents/infra/ui/components/useCvPaperSettings";
import { releaseFile, saveFile } from "../../../../documents/infra/ui/saveFile";
import { cvFileName } from "../../../../documents/models/CvLayout";
import { downloadCvDocumentAsync } from "../../../../documents/usecases/download-cv-document/DownloadCvDocumentAsync";
import { candidatePaths } from "../../../../routes/candidateRoutes";
import type { ApplicationChannel } from "../../../models/Application";
import {
  isMessageComplete,
  isRecipientValid,
  whatsAppUrl,
  type ApplicationContent,
  type ApplicationDraft,
  type ApplicationMessage,
} from "../../../models/ApplicationMessage";
import { ApplicationsFactory } from "../../repo/factory/ApplicationsFactory";
import { applicationsErrorMessage } from "../applicationsErrorMessage";

const PDF = "application/pdf";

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
  /** Envoie, ou note l'envoi ; rend le refus, sinon `null`. */
  onSend: (
    content: ApplicationContent,
    withLetter: boolean,
  ) => Promise<ErrorState | null>;
}

/**
 * UC-090, UC-092 : relire le message, puis l'envoyer. Par e-mail, CV IA
 * l'envoie. Par WhatsApp ou leur site, le candidat l'envoie lui-même avec son
 * CV, puis le dit : la candidature entre alors dans le suivi.
 */
export function useMessageComposer({
  draft,
  dialCode,
  tailoredCvId,
  onSend,
}: MessageComposerOptions) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const paper = useCvPaperSettings();
  const globalCv = useGetMyGlobalCvQuery();

  // 3. État local
  const [channel, setChannel] = useState<ApplicationChannel>(draft.channel);
  const [messages, setMessages] = useState(() =>
    ApplicationsFactory.toMessages(draft, dialCode),
  );
  const [withLetter, setWithLetter] = useState(draft.hasLetter);
  const [touched, setTouched] = useState(false);
  const [prepared, setPrepared] = useState<"files" | "shared" | null>(null);
  const [shareRefused, setShareRefused] = useState(false);
  const [pending, setPending] = useState<"file" | "send" | null>(null);
  const [fileFailed, setFileFailed] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const content: ApplicationContent = { channel, ...messages[channel] };
  const isRecipientOk = isRecipientValid(channel, content.recipient);
  const needsEmail = channel === "email" && draft.replyTo === null;
  const shares =
    channel === "whatsapp" &&
    content.recipient.trim() === "" &&
    !shareRefused &&
    canShareFiles();
  const openHref =
    channel === "whatsapp"
      ? whatsAppUrl(content.recipient, content.body)
      : content.recipient.trim();

  // 5. Actions
  const write = (change: Partial<ApplicationMessage>) =>
    setMessages((current) => ({
      ...current,
      [channel]: { ...current[channel], ...change },
    }));

  const selectChannel = (next: ApplicationChannel) => {
    setChannel(next);
    setPrepared(null);
    setTouched(false);
    setFileFailed(false);
    setError(null);
  };

  const fetchCv = async (): Promise<{ url: string; name: string } | null> => {
    setPending("file");
    setFileFailed(false);
    const result = paper.options
      ? await dispatch(
          downloadCvDocumentAsync({
            ...paper.options,
            kind: "pdf",
            language: draft.cvLanguage,
            tailoredCvId: tailoredCvId ?? undefined,
          }),
        )
      : null;
    setPending(null);
    if (result && downloadCvDocumentAsync.fulfilled.match(result))
      return {
        url: result.payload.url,
        name: cvFileName(
          globalCv.data?.document.identity.fullName ?? "",
          "pdf",
        ),
      };
    setFileFailed(true);
    return null;
  };

  /** Le CV sur le téléphone, et le message copié pour leur formulaire. */
  const prepare = async () => {
    setError(null);
    // La copie d'abord : le navigateur ne l'accepte que juste après le toucher.
    if (channel === "site")
      await navigator.clipboard?.writeText(content.body).catch(() => undefined);
    const cv = await fetchCv();
    if (!cv) return;
    saveFile(cv.url, cv.name);
    releaseFile(cv.url);
    setPrepared("files");
  };

  const share = async () => {
    setError(null);
    const cv = await fetchCv();
    if (!cv) return;
    try {
      const blob = await (await fetch(cv.url)).blob();
      await navigator.share({
        files: [new File([blob], cv.name, { type: PDF })],
        text: content.body,
      });
      setPrepared("shared");
    } catch (shareError: unknown) {
      const closed =
        shareError instanceof DOMException && shareError.name === "AbortError";
      // Partage refusé par le téléphone : le CV se télécharge, et le lien WhatsApp prend le relais.
      if (!closed) {
        saveFile(cv.url, cv.name);
        setShareRefused(true);
        setPrepared("files");
      }
    } finally {
      releaseFile(cv.url);
    }
  };

  const send = async () => {
    setTouched(true);
    if (!isMessageComplete(content)) return;
    setPending("send");
    setError(null);
    const refusal = await onSend(
      content,
      withLetter && draft.hasLetter && channel === "email",
    );
    if (refusal) {
      setPending(null);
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
    letter:
      draft.hasLetter && channel === "email"
        ? { isJoined: withLetter, set: setWithLetter }
        : null,
    isTailored: tailoredCvId !== null,
    replyTo: channel === "email" ? draft.replyTo : null,
    needsEmail,
    profileHref: candidatePaths.profile,
    canSend: isMessageComplete(content) && pending === null && !needsEmail,
    canOpen: isRecipientOk && content.body.trim() !== "" && pending === null,
    openHref: openHref || null,
    shares,
    pending,
    prepared,
    fileFailed,
    errorMessage: error ? applicationsErrorMessage(error, formatMessage) : null,
    prepare: () => void prepare(),
    share: () => void share(),
    send: () => void send(),
  };
}

export type MessageComposerBehavior = ReturnType<typeof useMessageComposer>;
