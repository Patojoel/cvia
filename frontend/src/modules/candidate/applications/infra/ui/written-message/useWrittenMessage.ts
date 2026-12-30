import { skipToken } from "@reduxjs/toolkit/query";
import { useRef, useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useGetMyCreditsQuery } from "@/modules/candidate/credits/infra/api/creditsApi";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";
import { generateUuid } from "@/shared/utils/generateUuid";

import type { LetterTone } from "../../../../cvs/models/CoverLetter";
import type { SendChannel } from "../../../models/Application";
import {
  WRITTEN_MESSAGE_COST,
  writtenMessagePollingInterval,
  type WrittenMessage,
} from "../../../models/WrittenMessage";
import { requestWrittenMessageAsync } from "../../../usecases/request-written-message/RequestWrittenMessageAsync";
import {
  applicationsApi,
  useGetMyWrittenMessageQuery,
} from "../../api/applicationsApi";
import { applicationsErrorMessage } from "../applicationsErrorMessage";

export interface WrittenMessageOptions {
  /** `null` : pas d'écriture proposée (relance). */
  offerId: string | null;
  tailoredCvId: string | null;
  channel: SendChannel;
}

/**
 * UC-098 : faire écrire le message. La demande part, le message se relit
 * toutes les 2 s, et `written` le rend une fois prêt.
 */
export function useWrittenMessage({
  offerId,
  tailoredCvId,
  channel,
}: WrittenMessageOptions) {
  // 1. Contexte
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 3. État local : les mêmes ids tant que la même demande n'a pas abouti.
  const attempt = useRef<{
    signature: string;
    messageId: string;
    idempotencyKey: string;
  } | null>(null);
  const [tone, setTone] = useState<LetterTone>("formal");
  const [messageId, setMessageId] = useState<string | null>(null);
  const [sending, setSending] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Lectures
  const cached = applicationsApi.endpoints.getMyWrittenMessage.useQueryState(
    messageId ?? skipToken,
  );
  const query = useGetMyWrittenMessageQuery(messageId ?? skipToken, {
    pollingInterval: writtenMessagePollingInterval(cached.data?.status),
  });
  const balance = useGetMyCreditsQuery(undefined, {
    skip: offerId === null,
  }).data?.balance;

  // 5. Dérivées
  const message: WrittenMessage | undefined =
    messageId === null ? undefined : query.currentData;
  const isUnreadable = messageId !== null && query.isError && !message;
  const isWriting =
    messageId !== null &&
    !isUnreadable &&
    (message === undefined || message.status === "writing");

  // 6. Actions
  const write = async () => {
    if (offerId === null) return;
    const wanted = { offerId, tailoredCvId, channel, tone };
    const signature = JSON.stringify(wanted);
    if (attempt.current?.signature !== signature)
      attempt.current = {
        signature,
        messageId: generateUuid(),
        idempotencyKey: generateUuid(),
      };
    const { messageId: id, idempotencyKey } = attempt.current;
    setSending(true);
    setError(null);
    const result = await dispatch(
      requestWrittenMessageAsync({ ...wanted, messageId: id, idempotencyKey }),
    );
    setSending(false);
    if (requestWrittenMessageAsync.fulfilled.match(result)) {
      attempt.current = null;
      setMessageId(result.payload.messageId);
    } else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    isOffered: offerId !== null,
    tone,
    setTone,
    cost: WRITTEN_MESSAGE_COST,
    balance: balance ?? null,
    canAfford: (balance ?? 0) >= WRITTEN_MESSAGE_COST,
    isSending: sending,
    isWriting,
    written: message?.status === "ready" ? message : null,
    hasFailed: message?.status === "failed",
    isUnreadable,
    retryRead: () => void query.refetch(),
    isRereading: query.isFetching,
    retryAction: error && canRetry(error) ? () => void write() : undefined,
    errorMessage: error ? applicationsErrorMessage(error, formatMessage) : null,
    write: () => void write(),
  };
}

export type WrittenMessageBehavior = ReturnType<typeof useWrittenMessage>;
