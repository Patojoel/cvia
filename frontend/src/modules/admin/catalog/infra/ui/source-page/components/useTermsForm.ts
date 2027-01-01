import { useState, type FormEvent } from "react";

import { useAppDispatch } from "@/app/store/hooks";

import { useAdminWrite } from "../../../../../components/useAdminWrite";
import {
  localDay,
  needsTermsNote,
  readTermsDraft,
  type SourceControl,
  type TermsDraft,
} from "../../../../models/SourceControl";
import { reviewSourceTermsAsync } from "../../../../usecases/review-source-terms/ReviewSourceTermsAsync";
import { useSourceDraft } from "./useSourceDraft";

/** UC-119 R6 à R9 : ce que disent les conditions, qui les a lues et quand. */
export function useTermsForm(source: SourceControl, onSaved: () => void) {
  const dispatch = useAppDispatch();
  const write = useAdminWrite();
  const [today] = useState(() => localDay(new Date()));
  const { version, draft, edit } = useSourceDraft<TermsDraft>(
    source,
    write.error,
    ({ terms }) => ({
      verdict: terms?.verdict ?? null,
      note: terms?.note ?? "",
      reviewerName: terms?.reviewerName ?? "",
      reviewedOn: today,
    }),
  );
  const needsNote = needsTermsNote(source.terms?.verdict ?? null, draft);
  const terms = needsNote ? null : readTermsDraft(draft, today);

  const send = async () => {
    if (!terms) return;
    const isDone = await write.run(() =>
      dispatch(
        reviewSourceTermsAsync({ sourceId: source.id, version, terms }),
      ).unwrap(),
    );
    if (isDone) onSaved();
  };

  return {
    draft,
    edit: (change: Partial<TermsDraft>) => {
      write.clearError();
      edit(change);
    },
    today,
    needsNote,
    canSend: terms !== null,
    error: write.error,
    isSending: write.isSubmitting,
    retry: () => void send(),
    submit: (event: FormEvent) => {
      event.preventDefault();
      void send();
    },
  };
}
