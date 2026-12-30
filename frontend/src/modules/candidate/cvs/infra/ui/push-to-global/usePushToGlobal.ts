import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import type { CvDocument } from "../../../models/CvDocument";
import { addToGlobal, globalAdditions } from "../../../models/globalAdditions";
import { editGlobalCvAsync } from "../../../usecases/edit-global-cv/EditGlobalCvAsync";
import { useGetMyGlobalCvQuery } from "../../api/cvsApi";
import { cvsErrorMessage } from "../cvsErrorMessage";

/**
 * UC-066 : après l'enregistrement d'un CV adapté, ce qu'il contient et que le
 * CV global n'a pas, une case par élément, rien de coché d'avance. « Ajouter »
 * enregistre le CV global avec les seuls éléments cochés ; gratuit.
 */
export function usePushToGlobal(tailored: CvDocument | null, asked: boolean) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const globalQuery = useGetMyGlobalCvQuery();
  const global = globalQuery.data;

  // 3. État local
  const [dismissed, setDismissed] = useState(false);
  const [checked, setChecked] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const additions =
    global && tailored ? globalAdditions(global.document, tailored) : [];

  // 5. Actions
  const confirm = async () => {
    if (!global || !tailored || checked.length === 0) return;
    setSaving(true);
    setError(null);
    const result = await dispatch(
      editGlobalCvAsync({
        document: addToGlobal(global.document, tailored, checked),
        version: global.version,
      }),
    );
    setSaving(false);
    if (editGlobalCvAsync.fulfilled.match(result)) setDismissed(true);
    else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    isOpen: asked && !dismissed && additions.length > 0,
    close: () => setDismissed(true),
    rows: additions.map((addition) => ({
      ...addition,
      checked: checked.includes(addition.key),
    })),
    toggle: (key: string) =>
      setChecked((current) =>
        current.includes(key)
          ? current.filter((k) => k !== key)
          : [...current, key],
      ),
    count: checked.length,
    saving,
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    confirm: () => void confirm(),
    retryAction: error && canRetry(error) ? () => void confirm() : undefined,
  };
}

export type PushToGlobalBehavior = ReturnType<typeof usePushToGlobal>;
