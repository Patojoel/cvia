import { RotateCwIcon } from "lucide-react";
import type { ReactNode } from "react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

/** Le bouton touché est souvent loin du message : l'échec vient à l'écran. */
const reveal = (alert: HTMLDivElement | null) =>
  alert?.scrollIntoView({ block: "nearest" });

/**
 * Une action qui n'a pas abouti : pourquoi, et « Réessayer » quand refaire la
 * même demande peut réussir (`canRetry`). Rien n'est rendu sans message. Pour
 * une lecture d'écran en échec, voir `QueryError`.
 */
export function ActionError({
  message,
  onRetry,
  isRetrying = false,
  className,
}: {
  message: ReactNode;
  /** Refait l'action avec ce qui est à l'écran maintenant ; absent : le message seul. */
  onRetry?: () => void;
  isRetrying?: boolean;
  className?: string;
}) {
  const { formatMessage } = useI18n();
  if (!message) return null;

  return (
    <Alert
      ref={reveal}
      variant="destructive"
      // Dégage l'en-tête et la barre du bouton principal.
      className={cn("scroll-mt-20 scroll-mb-32", className)}
    >
      <AlertDescription className="flex flex-col items-start gap-2">
        <span>{message}</span>
        {onRetry && (
          <Button
            type="button"
            variant="outline"
            pendingLabel={isRetrying && formatMessage({ id: "loading.retry" })}
            onClick={onRetry}
          >
            <RotateCwIcon aria-hidden="true" />
            {formatMessage({ id: "common.retry" })}
          </Button>
        )}
      </AlertDescription>
    </Alert>
  );
}
