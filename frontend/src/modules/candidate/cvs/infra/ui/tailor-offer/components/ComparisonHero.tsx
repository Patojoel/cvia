import { AppShellHero } from "@/components/app-shell";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { ScoreNumber } from "../../score/components/ScoreNumber";
import type { OfferComparisonBehavior } from "../useOfferComparison";

/** UC-094 : en tête de l'offre, le score du CV global sur cette offre. */
export function ComparisonHero({
  comparison,
  employer,
}: {
  comparison: OfferComparisonBehavior;
  employer: string;
}) {
  const { formatMessage } = useI18n();
  const found = comparison.found.length;
  const { total, state, score } = comparison;
  const caption = formatMessage({ id: "score.outOfGlobal" });

  if (state === "ready" && comparison.isFar)
    return (
      <AppShellHero className="gap-3 pb-5">
        <Employer name={employer} />
        <h2 className="text-[1.75rem] leading-[1.1] font-extrabold">
          {formatMessage({ id: "tailoring.far.title" })}
        </h2>
        <ScoreNumber value={score?.value ?? null} caption={caption} />
        <div aria-hidden="true" className="flex gap-1.5 md:max-w-xl">
          {Array.from({ length: total }, (_, index) => (
            <span
              key={index}
              className={cn(
                "h-3 flex-1 rounded-full",
                index < found ? "bg-highlight" : "bg-header-muted md:bg-muted",
              )}
            />
          ))}
        </div>
        <p className="font-medium">
          {formatMessage({
            id: "tailoring.far.count",
            values: { found, total },
          })}
        </p>
      </AppShellHero>
    );

  return (
    <AppShellHero overlap={state === "ready"}>
      <Employer name={employer} />
      {(state === "ready" || state === "unavailable") && (
        <ScoreNumber value={score?.value ?? null} caption={caption} />
      )}
    </AppShellHero>
  );
}

function Employer({ name }: { name: string }) {
  return name ? (
    <p className="text-center text-sm md:text-left md:text-muted-foreground">
      {name}
    </p>
  ) : null;
}
