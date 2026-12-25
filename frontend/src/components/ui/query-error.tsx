import { Mascot } from "@/components/mascot";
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
      className="surface flex flex-col items-center gap-3 p-4 text-center"
    >
      <Mascot mood="sorry" className="w-28" />
      <p className="max-w-sm">{formatMessage({ id: `errors.${kind}` })}</p>
      {onRetry && (
        <Button
          variant="outline"
          pendingLabel={isRetrying && formatMessage({ id: "loading.retry" })}
          onClick={onRetry}
        >
          {formatMessage({ id: "common.retry" })}
        </Button>
      )}
    </div>
  );
}
