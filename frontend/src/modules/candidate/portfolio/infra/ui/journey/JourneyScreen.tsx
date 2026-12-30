import { CheckIcon } from "lucide-react";
import type { ReactNode } from "react";

import { FocusActions, FocusScreen } from "@/components/focus-shell";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { JOURNEY_STEPS } from "../../../models/portfolioJourney";
import type { PortfolioJourneyBehavior } from "./usePortfolioJourney";

/** Le cadre d'une étape : les trois étapes, « Retour », la croix, l'action. */
export function JourneyScreen({
  journey,
  actions,
  children,
}: {
  journey: PortfolioJourneyBehavior;
  actions?: ReactNode;
  children: ReactNode;
}) {
  const { formatMessage } = useI18n();
  return (
    <FocusScreen
      title={formatMessage({ id: "portfolio.title.mine" })}
      back={
        journey.back
          ? {
              label: formatMessage({ id: "appShell.back" }),
              onClick: journey.back,
            }
          : undefined
      }
      steps={<Steps current={JOURNEY_STEPS.indexOf(journey.step)} />}
      quit={{
        href: candidatePaths.home,
        label: formatMessage({ id: "portfolio.journey.quit" }),
      }}
      actions={actions && <FocusActions>{actions}</FocusActions>}
    >
      {children}
    </FocusScreen>
  );
}

function Steps({ current }: { current: number }) {
  const { formatMessage } = useI18n();
  return (
    <ol
      aria-label={formatMessage({ id: "portfolio.journey.steps" })}
      className="grid auto-cols-fr grid-flow-col gap-2"
    >
      {JOURNEY_STEPS.map((step, index) => (
        <li
          key={step}
          aria-current={index === current ? "step" : undefined}
          className={cn(
            "flex min-w-0 flex-col gap-1 text-center text-xs",
            index === current ? "font-semibold" : "font-medium",
          )}
        >
          <span
            aria-hidden="true"
            className={cn(
              "h-1 rounded-full",
              index <= current ? "bg-highlight" : "bg-header-foreground/35",
            )}
          />
          <span className="flex items-center justify-center gap-1">
            {index < current && (
              <CheckIcon
                className="size-3.5"
                strokeWidth={3}
                aria-hidden="true"
              />
            )}
            {formatMessage({ id: `portfolio.journey.step.${step}` })}
          </span>
        </li>
      ))}
    </ol>
  );
}
