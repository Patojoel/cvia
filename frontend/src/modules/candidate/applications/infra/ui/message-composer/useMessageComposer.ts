import { useState } from "react";

import type { ErrorState } from "@/shared/errors/getErrorState";

import type { SendChannel } from "../../../models/Application";
import type {
  ApplicationContent,
  ApplicationDraft,
} from "../../../models/ApplicationMessage";
import { useApplicationFiles } from "./useApplicationFiles";
import { useMessageDraft } from "./useMessageDraft";
import { useMessageSending } from "./useMessageSending";

export interface MessageComposerOptions {
  draft: ApplicationDraft;
  dialCode: string;
  /** `null` : le CV global. */
  tailoredCvId: string | null;
  /** Note l'envoi ; rend le refus, sinon `null`. */
  onSend: (content: ApplicationContent) => Promise<ErrorState | null>;
}

/** UC-092 : la relance, relue et envoyée sur un seul écran. */
export function useMessageComposer({
  draft,
  dialCode,
  tailoredCvId,
  onSend,
}: MessageComposerOptions) {
  // 2. Lectures
  const files = useApplicationFiles({
    tailoredCvId,
    language: draft.cvLanguage,
    hasLetter: draft.hasLetter,
  });

  // 3. État local
  const message = useMessageDraft({ draft, dialCode });
  const [withLetter, setWithLetter] = useState(draft.hasLetter);
  const [opened, setOpened] = useState<"files" | "shared" | null>(null);

  const sending = useMessageSending({
    content: message.content,
    files,
    withLetter,
    onSend,
    onOpened: (how) => setOpened(how === "shared" ? "shared" : "files"),
  });

  // 7. Contrat rendu à la vue
  return {
    ...message,
    ...sending,
    selectChannel: (next: SendChannel) => {
      message.selectChannel(next);
      setOpened(null);
    },
    letter: draft.hasLetter
      ? { isJoined: withLetter, set: setWithLetter }
      : null,
    isTailored: tailoredCvId !== null,
    filesStatus: files.status,
    retryFiles: files.retry,
    canOpen: message.isComplete,
    opened,
    /** Le lien ouvre l'application ; les fichiers rejoignent l'appareil au même moment. */
    open: () => {
      files.save(withLetter);
      sending.open();
    },
    markSent: () => {
      message.leaveRecipient();
      sending.markSent();
    },
  };
}

export type MessageComposerBehavior = ReturnType<typeof useMessageComposer>;
