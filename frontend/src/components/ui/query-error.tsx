import { CircleAlertIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { ErrorKind, ErrorState } from "@/shared/errors/getErrorState";

const isErrorState = (error: unknown): error is ErrorState =>
  typeof error === "object" && error !== null && "kind" in error;

/**
 * État d'erreur d'un écran : dit pourquoi et quoi faire ensuite (CLAUDE.md),
 * avec un bouton pour réessayer.
 */
export function QueryError({
  error,
  onRetry,
  isRetrying = false,
}: {
  error: unknown;
  onRetry?: () => void;
  isRetrying?: boolean;
}) {
  const { formatMessage } = useI18n();
  const kind: ErrorKind = isErrorState(error) ? error.kind : "unknown";

  return (
    <div
      role="alert"
      className="flex flex-col items-start gap-3 rounded-lg border border-destructive/30 bg-destructive/5 p-4"
    >
      <p className="flex gap-2 text-sm">
        <CircleAlertIcon
          className="mt-0.5 size-4 shrink-0 text-destructive"
          aria-hidden="true"
        />
        {formatMessage({ id: `errors.${kind}` })}
      </p>
      {onRetry && (
        <Button variant="outline" disabled={isRetrying} onClick={onRetry}>
          {formatMessage({ id: "common.retry" })}
        </Button>
      )}
    </div>
  );
}
