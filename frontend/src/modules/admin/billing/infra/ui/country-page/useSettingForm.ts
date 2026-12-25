import { useState } from "react";

import { useAdminWrite } from "../../../../components/useAdminWrite";

/**
 * Un réglage enregistré seul : la saisie (ou la valeur en base), son
 * enregistrement, et les valeurs à jour après un « modifié entre-temps ».
 */
export function useSettingForm<T>(
  current: string,
  parse: (text: string) => T | null,
  save: (value: T) => Promise<unknown>,
) {
  const [edit, setEdit] = useState<string | null>(null);
  const [showIssue, setShowIssue] = useState(false);
  const [saved, setSaved] = useState(false);
  const write = useAdminWrite();
  const text = edit ?? current;

  return {
    text,
    change: (value: string) => {
      setEdit(value);
      setSaved(false);
      setShowIssue(false);
      write.clearError();
    },
    canSave: text.trim() !== current,
    isInvalid: showIssue,
    saved,
    isSubmitting: write.isSubmitting,
    error: write.error,
    submit: async () => {
      const value = parse(text);
      if (value === null) {
        setShowIssue(true);
        return;
      }
      const ok = await write.run(async () => {
        try {
          await save(value);
        } catch (failure: unknown) {
          if ((failure as { code?: string }).code === "CONCURRENCY_CONFLICT")
            setEdit(null);
          throw failure;
        }
      });
      if (ok) {
        setEdit(null);
        setSaved(true);
      }
    },
  };
}

export type SettingFormBehavior = ReturnType<typeof useSettingForm>;
