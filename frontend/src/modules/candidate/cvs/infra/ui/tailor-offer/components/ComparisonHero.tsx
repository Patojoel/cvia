import { AppShellHero } from "@/components/app-shell";
import { Spinner } from "@/components/ui/spinner";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { OfferComparisonBehavior } from "../useOfferComparison";

/** UC-068 : en tête de l'offre, combien de ses demandes sont dans le CV. */
export function ComparisonHero({
  comparison,
  employer,
}: {
  comparison: OfferComparisonBehavior;
  employer: string;
}) {
  const { formatMessage } = useI18n();
  const found = comparison.found.length;
  const { total, state } = comparison;

  if (state === "ready" && comparison.isFar)
    return (
      <AppShellHero className="gap-3 pb-5">
        <Employer name={employer} />
        <h2 className="text-[1.75rem] leading-[1.1] font-extrabold">
          {formatMessage({ id: "tailoring.far.title" })}
        </h2>
        <div aria-hidden="true" className="flex gap-1.5 md:max-w-xl">
          {Array.from({ length: total }, (_, index) => (
            <span
              key={index}
              className={cn(
                "h-11 flex-1 rounded-xl",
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
    <AppShellHero overlap>
      <Employer name={employer} />
      {state === "ready" && (
        <div className="flex items-end gap-3 px-1 pt-2 pb-1.5">
          <p className="text-[5.5rem] leading-[0.78] font-extrabold tracking-tighter text-highlight tabular-nums md:text-primary">
            {found}
          </p>
          <h2 className="text-xl leading-tight font-semibold">
            {formatMessage({
              id: "tailoring.found.title",
              values: { found, total },
            })}
          </h2>
        </div>
      )}
      {state === "comparing" && (
        <div role="status" className="flex items-center gap-3 px-1 py-3">
          <Spinner className="size-7 shrink-0" />
          <span className="flex flex-col">
            <span className="text-lg leading-tight font-semibold">
              {formatMessage({ id: "tailoring.comparing.title" })}
            </span>
            <span className="text-sm">
              {formatMessage({ id: "tailoring.comparing.text" })}
            </span>
          </span>
        </div>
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
