import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { APPLY_STEPS, type ApplyStep } from "../../../../models/applyFlow";

/** UC-114 R1 : les quatre étapes, toujours affichées. */
export function ApplySteps({ current }: { current: ApplyStep }) {
  const { formatMessage } = useI18n();
  const reached = APPLY_STEPS.indexOf(current);
  return (
    <ol
      aria-label={formatMessage({ id: "applications.apply.steps" })}
      className="grid grid-cols-4 gap-1.5 px-1 pt-1"
    >
      {APPLY_STEPS.map((step, index) => (
        <li
          key={step}
          aria-current={step === current ? "step" : undefined}
          className={cn(
            "flex min-w-0 flex-col gap-1.5 text-[0.8125rem]",
            step === current ? "font-bold" : "font-medium",
            index > reached && "text-header-foreground/75",
          )}
        >
          <span
            aria-hidden="true"
            className={cn(
              "h-1.5 rounded-full",
              index <= reached ? "bg-highlight" : "bg-header-muted",
            )}
          />
          {formatMessage({ id: `applications.apply.step.${step}` })}
        </li>
      ))}
    </ol>
  );
}
