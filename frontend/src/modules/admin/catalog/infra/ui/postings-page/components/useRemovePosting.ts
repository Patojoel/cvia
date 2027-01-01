import { useState, type FormEvent } from "react";

import { useAppDispatch } from "@/app/store/hooks";

import { useAdminWrite } from "../../../../../components/useAdminWrite";
import { removePostingAsync } from "../../../../usecases/remove-posting/RemovePostingAsync";

/** Retirer demande une raison : elle reste dans le journal. */
export function useRemovePosting(postingId: string, onRemoved: () => void) {
  const dispatch = useAppDispatch();
  const write = useAdminWrite();
  const [reason, setReason] = useState("");
  const written = reason.trim();

  const send = async () => {
    if (!written) return;
    const isDone = await write.run(() =>
      dispatch(removePostingAsync({ postingId, reason: written })).unwrap(),
    );
    if (isDone) onRemoved();
  };

  return {
    reason,
    write: (value: string) => {
      write.clearError();
      setReason(value);
    },
    canSend: written !== "",
    error: write.error,
    isSending: write.isSubmitting,
    retry: () => void send(),
    submit: (event: FormEvent) => {
      event.preventDefault();
      void send();
    },
  };
}
