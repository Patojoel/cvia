import type { FormEvent } from "react";

import { useAppDispatch } from "@/app/store/hooks";

import { useAdminWrite } from "../../../../../components/useAdminWrite";
import {
  isReadableMode,
  losesRobots,
  readAccessDraft,
  stopsReading,
  toAccessDraft,
  type AccessDraft,
  type SourceControl,
} from "../../../../models/SourceControl";
import { changeSourceAccessAsync } from "../../../../usecases/change-source-access/ChangeSourceAccessAsync";
import { useSourceDraft } from "./useSourceDraft";

/** UC-119 R6 : l'adresse de la liste d'offres et la façon de la lire. */
export function useAccessForm(source: SourceControl, onSaved: () => void) {
  const dispatch = useAppDispatch();
  const write = useAdminWrite();
  const { version, draft, edit } = useSourceDraft(
    source,
    write.error,
    ({ access }) => toAccessDraft(access),
  );

  const send = async () => {
    const isDone = await write.run(() =>
      dispatch(
        changeSourceAccessAsync({
          sourceId: source.id,
          version,
          access: readAccessDraft(draft),
        }),
      ).unwrap(),
    );
    if (isDone) onSaved();
  };

  return {
    draft,
    edit: (change: Partial<AccessDraft>) => {
      write.clearError();
      edit(change);
    },
    losesRobots: losesRobots(source, draft),
    stopsReading: stopsReading(source, draft),
    isUnreadableMode: draft.mode !== "" && !isReadableMode(draft.mode),
    error: write.error,
    isSending: write.isSubmitting,
    retry: () => void send(),
    submit: (event: FormEvent) => {
      event.preventDefault();
      void send();
    },
  };
}
