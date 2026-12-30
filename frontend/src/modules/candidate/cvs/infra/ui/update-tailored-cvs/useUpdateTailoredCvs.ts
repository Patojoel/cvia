import { skipToken } from "@reduxjs/toolkit/query";
import { useState } from "react";

import { useAppDispatch } from "@/app/store/hooks";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { updateTailoredCvsAsync } from "../../../usecases/update-tailored-cvs/UpdateTailoredCvsAsync";
import { useListMyTailoredCvUpdatesQuery } from "../../api/tailoredCvsApi";
import { cvsErrorMessage } from "../cvsErrorMessage";

/**
 * UC-067 : après l'enregistrement du CV global, les CV adaptés qu'il peut
 * mettre à jour, tous cochés ; « Mettre à jour » recopie les ajouts et les
 * changements, sans IA et gratuitement. Rien n'est retiré des CV adaptés.
 */
export function useUpdateTailoredCvs(asked: boolean) {
  // 1. Paramètres et outils
  const dispatch = useAppDispatch();
  const { formatMessage } = useI18n();

  // 2. Lectures
  const query = useListMyTailoredCvUpdatesQuery(asked ? undefined : skipToken, {
    refetchOnMountOrArgChange: true,
  });
  const cards = query.data ?? [];

  // 3. État local : les cases décochées (tout est coché d'avance).
  const [dismissed, setDismissed] = useState(false);
  const [unchecked, setUnchecked] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);
  const [updated, setUpdated] = useState<number | null>(null);
  const [error, setError] = useState<ErrorState | null>(null);

  // 4. Valeurs dérivées
  const chosen = cards.map((c) => c.id).filter((id) => !unchecked.includes(id));

  // 5. Actions
  const confirm = async () => {
    if (chosen.length === 0) return;
    setSaving(true);
    setError(null);
    const result = await dispatch(
      updateTailoredCvsAsync({ tailoredCvIds: chosen }),
    );
    setSaving(false);
    if (updateTailoredCvsAsync.fulfilled.match(result)) {
      setUpdated(result.payload.updated);
      setDismissed(true);
    } else setError(result.payload ?? { kind: "unknown" });
  };

  // 7. Contrat rendu à la vue
  return {
    isOpen: asked && !dismissed && cards.length > 0,
    close: () => setDismissed(true),
    rows: cards.map((card) => ({
      id: card.id,
      title: card.title,
      checked: !unchecked.includes(card.id),
    })),
    toggle: (id: string) =>
      setUnchecked((current) =>
        current.includes(id)
          ? current.filter((i) => i !== id)
          : [...current, id],
      ),
    count: chosen.length,
    saving,
    /** Le nombre de CV mis à jour, pour le message de confirmation. */
    updated,
    errorMessage: error ? cvsErrorMessage(error, formatMessage) : null,
    confirm: () => void confirm(),
    retryAction: error && canRetry(error) ? () => void confirm() : undefined,
  };
}

export type UpdateTailoredCvsBehavior = ReturnType<typeof useUpdateTailoredCvs>;
