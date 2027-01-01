import { RotateCwIcon } from "lucide-react";

import { ActionError } from "@/components/feedback/ActionError";
import { MascotFace } from "@/components/mascot";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { SearchPageBehavior } from "../useSearchPage";

/** UC-121 R6 : on lit déjà ses offres pendant que l'IA les compare au CV. */
export function RankingBlock({
  ranking,
}: {
  ranking: SearchPageBehavior["ranking"];
}) {
  const { formatMessage } = useI18n();

  if (ranking.isRunning)
    return (
      <section
        role="status"
        className="surface flex items-center gap-3 p-3 md:p-4"
      >
        <MascotFace />
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="font-semibold">
            {formatMessage({ id: "jobSearches.ranking.running" })}
          </span>
          <span className="text-sm text-muted-foreground">
            {formatMessage({ id: "jobSearches.ranking.runningHint" })}
          </span>
        </span>
      </section>
    );

  if (!ranking.hasFailed) return null;

  return (
    <section className="surface flex flex-col items-start gap-2 p-3 md:p-4">
      <h2 className="text-base leading-tight font-semibold">
        {formatMessage({ id: "jobSearches.ranking.failed" })}
      </h2>
      <p className="text-sm text-muted-foreground">
        {formatMessage({ id: "jobSearches.ranking.failedHint" })}
      </p>
      <Button
        variant="outline"
        className="min-h-11"
        pendingLabel={
          ranking.isSending && formatMessage({ id: "loading.rankOffers" })
        }
        onClick={ranking.retry}
      >
        <RotateCwIcon aria-hidden="true" />
        {formatMessage({ id: "jobSearches.ranking.retry" })}
      </Button>
      <ActionError message={ranking.errorMessage} className="w-full" />
    </section>
  );
}
