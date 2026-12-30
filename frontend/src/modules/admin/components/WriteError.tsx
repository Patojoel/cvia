import { ActionError } from "@/components/feedback/ActionError";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { canRetry } from "@/shared/errors/canRetry";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { adminErrorMessage } from "./adminErrorMessage";

/** Le refus d'une écriture, à côté du bouton qui l'a demandée. */
export function WriteError({
  error,
  onRetry,
}: {
  error: ErrorState | null;
  /** La même écriture ; proposée seulement après une panne. */
  onRetry?: () => void;
}) {
  const { formatMessage } = useI18n();
  return (
    <ActionError
      message={error && adminErrorMessage(error, formatMessage)}
      onRetry={canRetry(error) ? onRetry : undefined}
    />
  );
}
