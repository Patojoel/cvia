import { RefreshCwIcon } from "lucide-react";

import { BlockLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { ScorePhase } from "../../../../models/scores";

export interface ScoreNoticeProps {
  phase: ScorePhase;
  /** Le dernier score connu, gardé à l'écran pendant ce temps. */
  value: number | null | undefined;
  /** Ce qui reste enregistré quand le calcul échoue. */
  subject: "offer" | "cv";
  isRetrying: boolean;
  retry: () => void;
}

/** R9 : le calcul en cours (la mascotte), en échec, ou la limite du jour. */
export function ScoreNotice({
  phase,
  value,
  subject,
  isRetrying,
  retry,
}: ScoreNoticeProps) {
  const { formatMessage } = useI18n();
  if (phase === "ready") return null;
  if (phase === "computing")
    return (
      <BlockLoader
        label={formatMessage({
          id:
            typeof value === "number" ? "score.recomputing" : "score.computing",
        })}
      />
    );
  return (
    <section
      role="status"
      className="surface flex flex-col items-start gap-2 p-3 text-sm md:p-4"
    >
      <h2 className="text-base font-semibold">
        {formatMessage({
          id:
            phase !== "limit"
              ? "score.failed.title"
              : typeof value === "number"
                ? "score.limit.title"
                : "score.soon",
        })}
      </h2>
      <p className="text-muted-foreground">
        {formatMessage({
          id:
            phase === "limit" ? "score.limit.text" : `score.failed.${subject}`,
        })}
        {phase === "unavailable" && typeof value === "number" && (
          <> {formatMessage({ id: "score.last" })}</>
        )}
      </p>
      {phase === "unavailable" && (
        <Button
          variant="outline"
          className="min-h-11"
          onClick={retry}
          pendingLabel={isRetrying && formatMessage({ id: "loading.retry" })}
        >
          <RefreshCwIcon aria-hidden="true" />
          {formatMessage({ id: "common.retry" })}
        </Button>
      )}
    </section>
  );
}
