import { WifiOffIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useGetApiStatusQuery } from "../api/statusApi";

/**
 * Prévient seulement quand le service ne répond pas ou répond mal : quand tout
 * va bien, rien ne s'affiche. Dit quoi faire ensuite et permet de réessayer.
 */
export function ServiceStatusNotice() {
  const { formatMessage } = useI18n();
  const { data, isError, isFetching, refetch } = useGetApiStatusQuery();

  if (!isError && data?.health !== "degraded") return null;

  return (
    <div
      role="alert"
      className="flex items-center gap-3 rounded-xl border bg-card p-3"
    >
      <WifiOffIcon
        className="size-5 shrink-0 text-muted-foreground"
        aria-hidden="true"
      />
      <p className="flex-1 text-sm">
        {formatMessage({ id: isError ? "errors.network" : "status.degraded" })}
      </p>
      <Button
        variant="outline"
        disabled={isFetching}
        onClick={() => void refetch()}
      >
        {formatMessage({ id: "common.retry" })}
      </Button>
    </div>
  );
}
