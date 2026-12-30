import { useState } from "react";

import type { SendChannel } from "../../../models/Application";
import { restoredMessages, type MessageEdits } from "../../../models/applyFlow";
import {
  isMessageComplete,
  isRecipientValid,
  offerPage,
  type ApplicationContent,
  type ApplicationDraft,
  type ApplicationMessage,
} from "../../../models/ApplicationMessage";
import {
  isMessageEdited,
  type WrittenMessage,
} from "../../../models/WrittenMessage";
import { ApplicationsFactory } from "../../repo/factory/ApplicationsFactory";

/**
 * UC-090, UC-092 : le message proposé, à relire et à corriger, pour chaque
 * manière d'envoyer.
 */
export function useMessageDraft({
  draft,
  dialCode,
  initial,
  written = null,
}: {
  draft: ApplicationDraft;
  dialCode: string;
  /** Ce que le candidat avait déjà changé (UC-114 R1). */
  initial?: { channel: SendChannel | null; edits: MessageEdits };
  /** UC-098 : le message écrit, une fois prêt. */
  written?: WrittenMessage | null;
}) {
  // 3. État local
  const [channel, setChannel] = useState<SendChannel>(
    () => initial?.channel ?? draft.channel,
  );
  /** Les textes proposés : le brouillon, puis le dernier message écrit. */
  const [proposed, setProposed] = useState(() =>
    ApplicationsFactory.toMessages(draft, dialCode),
  );
  const [messages, setMessages] = useState(() =>
    restoredMessages(proposed, initial?.edits ?? {}),
  );
  const [appliedId, setAppliedId] = useState<string | null>(null);
  const [copy, setCopy] = useState<"done" | "refused" | null>(null);
  const [touched, setTouched] = useState(false);

  // UC-098 : le message prêt remplace le texte de sa manière d'envoyer, une fois.
  if (written && written.id !== appliedId) {
    const text = (current: ApplicationMessage): ApplicationMessage => ({
      ...current,
      subject: written.channel === "email" ? written.subject : "",
      body: written.body,
    });
    setAppliedId(written.id);
    setCopy(null);
    setMessages((all) => ({
      ...all,
      [written.channel]: text(all[written.channel]),
    }));
    setProposed((all) => ({
      ...all,
      [written.channel]: text(all[written.channel]),
    }));
  }

  // 4. Valeurs dérivées
  const content: ApplicationContent = { channel, ...messages[channel] };

  // 5. Actions
  const write = (change: Partial<ApplicationMessage>) =>
    setMessages((current) => ({
      ...current,
      [channel]: { ...current[channel], ...change },
    }));

  const copyMessage = async () => {
    try {
      await navigator.clipboard.writeText(content.body);
      setCopy("done");
    } catch {
      setCopy("refused");
    }
  };

  // 7. Contrat rendu à la vue
  return {
    channel,
    selectChannel: (next: SendChannel) => {
      setChannel(next);
      setCopy(null);
      setTouched(false);
    },
    content,
    messages,
    proposed,
    isEdited: isMessageEdited(channel, messages[channel], proposed[channel]),
    isComplete: isMessageComplete(content),
    setRecipient: (recipient: string) => write({ recipient }),
    setSubject: (subject: string) => write({ subject }),
    setBody: (body: string) => {
      setCopy(null);
      write({ body });
    },
    copy,
    copyMessage: () => void copyMessage(),
    leaveRecipient: () => setTouched(true),
    /** Le champ vide se dit avant d'essayer ; une faute, seulement après l'avoir quitté. */
    recipientState: isRecipientValid(channel, content.recipient)
      ? ("ok" as const)
      : content.recipient.trim() === ""
        ? ("missing" as const)
        : touched
          ? ("invalid" as const)
          : ("ok" as const),
    offerHref: offerPage(draft.offerUrl),
  };
}

export type MessageDraftBehavior = ReturnType<typeof useMessageDraft>;
