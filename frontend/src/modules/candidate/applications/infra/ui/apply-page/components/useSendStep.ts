import { currentGesture } from "../../../../models/applyFlow";
import { useApplicationFiles } from "../../message-composer/useApplicationFiles";
import { useMessageSending } from "../../message-composer/useMessageSending";
import type { ApplyFlowBehavior } from "../useApplyFlow";

/** UC-114 R5 : les trois gestes, puis « C'est envoyé ». */
export function useSendStep(flow: ApplyFlowBehavior) {
  const { content, copy, copyMessage } = flow.message;
  const { withLetter } = flow;

  // 2. Lectures : les fichiers, préparés dès l'ouverture de l'étape.
  const files = useApplicationFiles({
    tailoredCvId: flow.tailoredCvId,
    language: flow.draft.cvLanguage,
    hasLetter: flow.letter.isAvailable,
  });

  // 4. Valeurs dérivées : un autre message ou d'autres fichiers se rouvrent.
  const signature = JSON.stringify([content, withLetter]);
  const isDownloaded = flow.saved.downloadedWithLetter === withLetter;
  const openedFor = flow.saved.openedFor;
  const isOpened =
    openedFor === `link:${signature}` || openedFor === `shared:${signature}`;

  const sending = useMessageSending({
    content,
    files,
    withLetter,
    onSend: flow.send,
    onOpened: (how) => flow.change({ openedFor: `${how}:${signature}` }),
  });

  // 7. Contrat rendu à la vue
  return {
    ...sending,
    channel: content.channel,
    recipient: content.recipient,
    fileNames: files.names(withLetter),
    filesStatus: files.status,
    retryFiles: files.retry,
    download: () => {
      files.save(withLetter);
      flow.change({ downloadedWithLetter: withLetter });
    },
    isDownloaded,
    isOpened,
    isShared: openedFor === `shared:${signature}`,
    gesture: currentGesture({ isDownloaded, isOpened }),
    /** Ouvert, ou message copié pour le coller soi-même. */
    canSayItIsSent: isOpened || copy === "done",
    copy,
    copyMessage,
  };
}

export type SendStepBehavior = ReturnType<typeof useSendStep>;
