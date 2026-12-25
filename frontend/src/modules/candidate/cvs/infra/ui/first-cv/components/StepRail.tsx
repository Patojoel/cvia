import { CheckIcon } from "lucide-react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { FirstCvStage } from "../../../../models/firstCvFlow";

/** Les étapes numérotées : faites (cochées), en cours, à venir. */
export function StepRail({
  stages,
  current,
}: {
  stages: readonly FirstCvStage[];
  current: number;
}) {
  const { formatMessage } = useI18n();
  return (
    <ol
      aria-label={formatMessage({ id: "firstCv.steps" })}
      className="grid auto-cols-fr grid-flow-col"
    >
      {stages.map((stage, index) => {
        const isDone = index < current;
        const isCurrent = index === current;
        return (
          <li
            key={stage}
            aria-current={isCurrent ? "step" : undefined}
            className={cn(
              "relative flex min-w-0 flex-col items-center gap-1 text-xs",
              isCurrent ? "font-semibold" : "font-medium",
              // Le trait qui relie à l'étape précédente.
              index > 0 &&
                "before:absolute before:top-3.5 before:right-[calc(50%+1.125rem)] before:left-[calc(-50%+1.125rem)] before:h-0.5 before:rounded-full before:bg-header-foreground/35",
              index > 0 && index <= current && "before:bg-highlight",
            )}
          >
            <span
              className={cn(
                "flex size-7 items-center justify-center rounded-full text-sm font-semibold",
                isDone && "bg-highlight text-highlight-foreground",
                isCurrent && "bg-header-foreground text-header",
                !isDone &&
                  !isCurrent &&
                  "bg-header-muted text-header-foreground",
              )}
            >
              {isDone ? (
                <CheckIcon
                  className="size-4 animate-in zoom-in-50 motion-reduce:animate-none"
                  strokeWidth={3}
                  aria-hidden="true"
                />
              ) : (
                index + 1
              )}
            </span>
            {formatMessage({ id: `firstCv.stage.${stage}` })}
          </li>
        );
      })}
    </ol>
  );
}
