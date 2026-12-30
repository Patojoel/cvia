import type { SendChannel } from "./Application";
import {
  isRecipientValid,
  type ApplicationMessage,
  type ApplicationMessages,
} from "./ApplicationMessage";

/** UC-114 R1 : les quatre étapes pour postuler, dans l'ordre. */
export const APPLY_STEPS = ["cv", "letter", "message", "send"] as const;
export type ApplyStep = (typeof APPLY_STEPS)[number];

export const nextStep = (step: ApplyStep): ApplyStep | null =>
  APPLY_STEPS[APPLY_STEPS.indexOf(step) + 1] ?? null;

export const previousStep = (step: ApplyStep): ApplyStep | null =>
  APPLY_STEPS[APPLY_STEPS.indexOf(step) - 1] ?? null;

/** Le nombre d'étapes validées : un retour en arrière n'en retire aucune. */
export const confirmStep = (confirmed: number, step: ApplyStep): number =>
  Math.max(confirmed, APPLY_STEPS.indexOf(step) + 1);

/**
 * L'étape à montrer pour celle que l'adresse demande : jamais au-delà de la
 * première étape non validée, ni à l'envoi avec un message incomplet.
 */
export const allowedStep = (
  requested: string | null,
  confirmed: number,
  isMessageComplete: boolean,
): ApplyStep => {
  const wanted = APPLY_STEPS.find((step) => step === requested) ?? "cv";
  const reachable = isMessageComplete ? confirmed : Math.min(confirmed, 2);
  const furthest = APPLY_STEPS[Math.min(reachable, APPLY_STEPS.length - 1)]!;
  return APPLY_STEPS.indexOf(wanted) <= APPLY_STEPS.indexOf(furthest)
    ? wanted
    : furthest;
};

/** R5 : télécharger, ouvrir, puis joindre et envoyer. Le geste à faire maintenant. */
export const currentGesture = ({
  isDownloaded,
  isOpened,
}: {
  isDownloaded: boolean;
  isOpened: boolean;
}): 1 | 2 | 3 => (!isDownloaded ? 1 : !isOpened ? 2 : 3);

/** R4 : sans adresse dans l'annonce, son champ est ouvert. Par WhatsApp, elle n'est pas obligatoire. */
export const isRecipientAsked = (
  channel: SendChannel,
  proposedRecipient: string,
): boolean =>
  channel === "email" && !isRecipientValid(channel, proposedRecipient);

export type MessageEdits = Partial<Record<SendChannel, ApplicationMessage>>;

const isSame = (a: ApplicationMessage, b: ApplicationMessage): boolean =>
  a.recipient === b.recipient && a.subject === b.subject && a.body === b.body;

/** Les messages que le candidat a changés : les seuls à garder. */
export const editedMessages = (
  current: ApplicationMessages,
  proposed: ApplicationMessages,
): MessageEdits => ({
  ...(isSame(current.email, proposed.email) ? {} : { email: current.email }),
  ...(isSame(current.whatsapp, proposed.whatsapp)
    ? {}
    : { whatsapp: current.whatsapp }),
});

export const restoredMessages = (
  proposed: ApplicationMessages,
  edits: MessageEdits,
): ApplicationMessages => ({ ...proposed, ...edits });

/** Ce qui ne doit pas se perdre en quittant l'écran ou en rechargeant la page. */
export interface ApplyDraft {
  /** Les mêmes ids à chaque essai : l'envoi n'est noté qu'une fois (UC-090 R8). */
  applicationId: string;
  sendId: string;
  confirmed: number;
  /** `null` : la manière proposée. */
  channel: SendChannel | null;
  edits: MessageEdits;
  /** La lettre part avec le CV, quand elle existe. */
  isJoined: boolean;
  /** Ce qui a été téléchargé : avec ou sans la lettre ; `null` : rien. */
  downloadedWithLetter: boolean | null;
  /** L'envoi ouvert (manière, destinataire, texte) ; un autre message se rouvre. */
  openedFor: string | null;
}

export const newApplyDraft = (ids: {
  applicationId: string;
  sendId: string;
}): ApplyDraft => ({
  ...ids,
  confirmed: 0,
  channel: null,
  edits: {},
  isJoined: true,
  downloadedWithLetter: null,
  openedFor: null,
});

/**
 * L'étape CV : on confirme dès que le CV est lu. L'aperçu, lui, peut manquer
 * (réseau instable) : il se réessaie sans bloquer.
 */
export const cvStepState = ({
  hasDocument,
  hasDocumentFailed,
  hasLayout,
  hasLayoutFailed,
}: {
  hasDocument: boolean;
  hasDocumentFailed: boolean;
  hasLayout: boolean;
  hasLayoutFailed: boolean;
}): { view: "preview" | "loading" | "error"; canConfirm: boolean } => ({
  view:
    hasDocument && hasLayout
      ? "preview"
      : (!hasDocument && hasDocumentFailed) || (!hasLayout && hasLayoutFailed)
        ? "error"
        : "loading",
  canConfirm: hasDocument,
});

/** Les fichiers à télécharger ; sans mise en page, ils ne viendront pas : le dire. */
export const filesStatus = ({
  isReady,
  hasFailed,
  hasLayoutFailed,
}: {
  isReady: boolean;
  hasFailed: boolean;
  hasLayoutFailed: boolean;
}): "ready" | "failed" | "loading" =>
  isReady ? "ready" : hasFailed || hasLayoutFailed ? "failed" : "loading";
