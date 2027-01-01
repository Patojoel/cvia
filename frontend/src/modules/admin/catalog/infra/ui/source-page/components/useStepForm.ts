import { useState, type FormEvent } from "react";

import { useAppDispatch } from "@/app/store/hooks";

import { useAdminWrite } from "../../../../../components/useAdminWrite";
import { discardSourceAsync } from "../../../../usecases/discard-source/DiscardSourceAsync";
import { reopenSourceAsync } from "../../../../usecases/reopen-source/ReopenSourceAsync";
import { stopSourceAsync } from "../../../../usecases/stop-source/StopSourceAsync";

export type StepChange = "discard" | "reopen" | "stop";

/** UC-119 R7, R11 : écarter un site ou le reprendre demande un texte ; l'arrêter, non. */
export function useStepForm(
  sourceId: string,
  step: StepChange,
  onSaved: () => void,
) {
  const dispatch = useAppDispatch();
  const write = useAdminWrite();
  const [text, setText] = useState("");
  const written = text.trim();
  const canSend = written !== "" || step === "stop";

  const send = async () => {
    if (!canSend) return;
    const isDone = await write.run(() =>
      step === "discard"
        ? dispatch(discardSourceAsync({ sourceId, reason: written })).unwrap()
        : step === "stop"
          ? dispatch(
              stopSourceAsync({ sourceId, reason: written || null }),
            ).unwrap()
          : dispatch(
              reopenSourceAsync({ sourceId, writtenAgreement: written }),
            ).unwrap(),
    );
    if (isDone) onSaved();
  };

  return {
    text,
    write: (value: string) => {
      write.clearError();
      setText(value);
    },
    canSend,
    error: write.error,
    isSending: write.isSubmitting,
    retry: () => void send(),
    submit: (event: FormEvent) => {
      event.preventDefault();
      void send();
    },
  };
}
