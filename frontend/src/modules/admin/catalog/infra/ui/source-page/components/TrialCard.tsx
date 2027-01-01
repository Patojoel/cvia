import { FilterIcon, PlayIcon } from "lucide-react";

import { BlockLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { WriteError } from "../../../../../components/WriteError";
import type { SourceCardProps } from "../useSourcePage";
import { ControlCard } from "./ControlCard";
import { TrialResult } from "./TrialResult";
import { useTrial } from "./useTrial";

/** R10 : ce que le service lit vraiment sur ce site, avant de l'activer. */
export function TrialCard({ source }: Pick<SourceCardProps, "source">) {
  const { formatMessage } = useI18n();
  const behavior = useTrial(source);
  const { outcome, trial } = behavior;

  return (
    <ControlCard
      state={outcome === "read" ? "done" : "todo"}
      title={formatMessage({ id: "admin.source.trial" })}
    >
      {outcome === "running" ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.trial" })} />
      ) : (
        <>
          <p className="text-sm" aria-live="polite">
            {formatMessage({ id: `admin.source.trial.${outcome}` })}
          </p>
          {trial && (outcome === "read" || outcome === "unread") && (
            <TrialResult trial={trial} />
          )}
          {behavior.suggestedFilter && (
            <div className="flex flex-col gap-2 rounded-lg bg-muted p-3 text-sm">
              <p className="wrap-anywhere">
                {formatMessage({
                  id: "admin.source.trial.filter",
                  values: { filter: behavior.suggestedFilter },
                })}
              </p>
              <WriteError
                error={behavior.filterError}
                onRetry={behavior.keepFilter}
              />
              <Button
                variant="outline"
                pendingLabel={
                  behavior.isKeepingFilter &&
                  formatMessage({ id: "admin.loading.save" })
                }
                onClick={behavior.keepFilter}
              >
                <FilterIcon aria-hidden="true" />
                {formatMessage({ id: "admin.source.trial.filter.keep" })}
              </Button>
            </div>
          )}
          <WriteError error={behavior.error} onRetry={behavior.start} />
          <Button
            variant={outcome === "read" ? "outline" : "default"}
            disabled={!behavior.canTry}
            aria-describedby={behavior.canTry ? undefined : "trial-blocked"}
            pendingLabel={
              behavior.isStarting &&
              formatMessage({ id: "admin.loading.trial" })
            }
            onClick={behavior.start}
          >
            <PlayIcon aria-hidden="true" />
            {formatMessage({
              id:
                outcome === "none"
                  ? "admin.source.trial.start"
                  : "admin.source.trial.again",
            })}
          </Button>
          {!behavior.canTry && (
            <p id="trial-blocked" className="text-xs text-muted-foreground">
              {formatMessage({ id: "admin.source.trial.blocked" })}
            </p>
          )}
        </>
      )}
    </ControlCard>
  );
}
