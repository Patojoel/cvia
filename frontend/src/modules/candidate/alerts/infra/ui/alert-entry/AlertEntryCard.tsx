import { BellIcon, ChevronRightIcon } from "lucide-react";
import { Link } from "react-router-dom";

import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { candidatePaths } from "../../../../routes/candidateRoutes";

/**
 * UC-103 : « Recevoir ces offres chaque jour ». Avec une recherche en cours,
 * ouvre une alerte préremplie ; sinon l'écran des alertes.
 */
export function AlertEntryCard({
  search,
}: {
  search?: { job: string; town: string };
}) {
  const { formatMessage } = useI18n();

  return (
    <Link
      to={search ? candidatePaths.newAlert(search) : candidatePaths.alerts}
      className="surface flex min-h-14 items-center gap-3 px-3 py-3 text-left outline-none focus-visible:ring-3 focus-visible:ring-ring/40"
    >
      <BellIcon className="size-5 shrink-0 text-primary" aria-hidden="true" />
      <span className="flex min-w-0 flex-1 flex-col">
        <span className="text-[0.9375rem] leading-tight font-semibold">
          {formatMessage({
            id: search ? "alerts.entry.these" : "alerts.entry.title",
          })}
        </span>
        <span className="text-[0.8125rem] text-muted-foreground">
          {formatMessage({ id: "alerts.entry.hint" })}
        </span>
      </span>
      <ChevronRightIcon
        className="size-5 shrink-0 text-muted-foreground"
        aria-hidden="true"
      />
    </Link>
  );
}
