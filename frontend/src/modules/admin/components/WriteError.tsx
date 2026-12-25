import { Alert, AlertDescription } from "@/components/ui/alert";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { ErrorState } from "@/shared/errors/getErrorState";

import { adminErrorMessage } from "./adminErrorMessage";

/** Le refus d'une écriture, à côté du bouton qui l'a demandée. */
export function WriteError({ error }: { error: ErrorState | null }) {
  const { formatMessage } = useI18n();
  if (!error) return null;
  return (
    <Alert variant="destructive" role="alert">
      <AlertDescription>
        {adminErrorMessage(error, formatMessage)}
      </AlertDescription>
    </Alert>
  );
}
